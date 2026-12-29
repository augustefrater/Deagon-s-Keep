using System.Security.Claims;
using DragonsKeep.Api.Auth;
using DragonsKeep.Api.Campaigns;
using DragonsKeep.Api.Rules;
using DragonsKeep.Infrastructure;
using DragonsKeep.Infrastructure.Campaigns;
using DragonsKeep.Infrastructure.Characters;
using DragonsKeep.Rules.Characters;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DragonsKeep.Api.Characters;

/// <summary>
/// Les personnages d'une campagne : rattacher le sien, la fiche de groupe, et détacher. Les routes contiennent {campaignId} :
/// elles utilisent les politiques des campagnes (un non-membre reçoit 404).
/// </summary>
public static class CampaignCharacterEndpoints
{
    public static IEndpointRouteBuilder MapCampaignCharacterEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/campaigns/{campaignId:guid}/characters")
            .WithTags("Characters")
            .RequireAuthorization(CampaignPolicies.Member)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("", ListCampaignCharactersAsync)
            .WithSummary("List the characters of a campaign as the party sees them: sheet values and hit points, "
                + "without build or notes. Members only.");
        group.MapPost("", AttachCharacterAsync)
            .WithSummary("Attach one of your finalized characters to a campaign you play in: one per player, "
                + "on the campaign's ruleset. Players only.")
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapDelete("/{characterId:guid}", DetachCharacterAsync)
            .WithSummary("Detach a character from a campaign: it stays with its owner. Its owner or the game master.")
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return routes;
    }

    /// <summary>
    /// Une requête pour les personnages et le nom de leur propriétaire, puis une évaluation par personnage : la fiche
    /// n'est pas stockée. Les règles viennent du cache, une seule version pour toute la campagne.
    /// </summary>
    private static async Task<Ok<List<CampaignCharacter>>> ListCampaignCharactersAsync(
        Guid campaignId,
        AppDbContext db,
        RulesetCache rulesets,
        CancellationToken cancellationToken)
    {
        // Seulement les personnages prêts : le rattachement l'exige déjà, c'est ce qui garantit un état et une fiche.
        var rows = await (
            from character in db.Characters
            where character.CampaignId == campaignId && character.Status == CharacterStatus.Ready
            join owner in db.Users on character.OwnerId equals owner.Id
            orderby character.Name, character.Id
            select new
            {
                character.Id,
                character.Name,
                character.Level,
                character.OwnerId,
                OwnerDisplayName = owner.DisplayName,
                character.RulesetVersionId,
                character.Build,
                character.State,
            })
            .ToListAsync(cancellationToken);

        var party = new List<CampaignCharacter>(rows.Count);
        foreach (var row in rows)
        {
            var ruleset = await rulesets.GetAsync(row.RulesetVersionId, db, cancellationToken);
            var state = row.State ?? throw new InvalidOperationException($"Ready character {row.Id} has no state.");
            var sheet = CharacterEvaluator.Evaluate(row.Build, state, ruleset).Sheet
                ?? throw new InvalidOperationException($"Ready character {row.Id} has no sheet.");
            var @class = row.Build.Classes is [var first, ..] ? first.Class : null;

            party.Add(new CampaignCharacter(
                row.Id,
                row.Name,
                row.Level,
                row.Build.Species,
                @class,
                row.OwnerId,
                row.OwnerDisplayName,
                sheet.ArmorClass,
                sheet.PassivePerception,
                // L'entrée d'incantation de la classe a pour source le slug de la classe.
                sheet.Spellcasting.FirstOrDefault(source => source.Source == @class)?.SaveDc,
                new CampaignCharacterHitPoints(state.Hp.Current, sheet.HitPoints.Max, state.Hp.Temporary),
                state.Conditions));
        }

        return TypedResults.Ok(party);
    }

    /// <summary>
    /// Les cas d'échec, dans l'ordre : le personnage n'est pas le sien (404, on n'apprend pas qu'il existe), le MJ (403),
    /// puis les conflits avec l'état du personnage ou de la campagne (409).
    /// </summary>
    private static async Task<Results<Ok<CharacterDetails>, NotFound, ProblemHttpResult>> AttachCharacterAsync(
        Guid campaignId,
        AttachCharacterRequest request,
        ClaimsPrincipal principal,
        HttpContext httpContext,
        AppDbContext db,
        RulesetCache rulesets,
        CancellationToken cancellationToken)
    {
        var userId = principal.GetUserId();
        var character = await db.Characters
            .SingleOrDefaultAsync(c => c.Id == request.CharacterId && c.OwnerId == userId, cancellationToken);
        if (character is null)
        {
            return TypedResults.NotFound();
        }

        // Le MJ mène la campagne, il n'y joue pas.
        if (httpContext.GetCampaignRole() == CampaignRole.Gm)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "The game master cannot attach a character to the campaign they run.");
        }

        if (character.Status != CharacterStatus.Ready)
        {
            return Conflict("Finalize the character before attaching it to a campaign.");
        }

        if (character.CampaignId is not null)
        {
            return Conflict("The character is already in a campaign.");
        }

        var campaignVersionId = await db.Campaigns
            .Where(c => c.Id == campaignId)
            .Select(c => c.RulesetVersionId)
            .SingleOrDefaultAsync(cancellationToken);
        if (campaignVersionId != character.RulesetVersionId)
        {
            return Conflict("The character and the campaign use different versions of the rules.");
        }

        character.CampaignId = campaignId;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The character has changed since it was read. Reload it and try again.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // L'index unique (campaign_id, owner_id) : un seul personnage par joueur et par campagne. C'est la base
            // qui le garantit, même pour deux rattachements simultanés.
            return Conflict("You already have a character in this campaign.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            // La campagne a été supprimée entre la vérification des droits et l'écriture.
            return TypedResults.NotFound();
        }

        var details = CharacterEndpoints.CharacterRow.From(character);
        return TypedResults.Ok(await CharacterEndpoints.ToDetailsAsync(details, db, rulesets, cancellationToken));
    }

    /// <summary>
    /// La politique Member a vérifié l'appartenance à la campagne ; la règle « propriétaire ou MJ » est vérifiée ici,
    /// parce qu'elle dépend du personnage (section 6.3). Rien n'est supprimé : seul campaign_id est remis à null.
    /// </summary>
    private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> DetachCharacterAsync(
        Guid campaignId,
        Guid characterId,
        ClaimsPrincipal principal,
        HttpContext httpContext,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        // Un personnage qui n'est pas dans cette campagne n'existe pas pour elle : 404.
        var character = await db.Characters
            .SingleOrDefaultAsync(c => c.Id == characterId && c.CampaignId == campaignId, cancellationToken);
        if (character is null)
        {
            return TypedResults.NotFound();
        }

        // Un autre joueur voit le personnage dans la fiche de groupe, mais ne peut pas le retirer : 403.
        if (character.OwnerId != principal.GetUserId() && httpContext.GetCampaignRole() != CampaignRole.Gm)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Only the character's owner or the game master can detach it.");
        }

        character.CampaignId = null;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The character has changed since it was read. Reload it and try again.");
        }

        return TypedResults.NoContent();
    }

    private static ProblemHttpResult Conflict(string title) =>
        TypedResults.Problem(statusCode: StatusCodes.Status409Conflict, title: title);
}
