using System.Security.Claims;
using DragonsKeep.Api.Auth;
using DragonsKeep.Api.Rules;
using DragonsKeep.Infrastructure;
using DragonsKeep.Infrastructure.Characters;
using DragonsKeep.Infrastructure.Rules;
using DragonsKeep.Rules.Characters;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace DragonsKeep.Api.Characters;

/// <summary>
/// Personnages : le moteur (DragonsKeep.Rules) calcule la fiche et les erreurs, l'API charge, enregistre
/// et contrôle l'accès. Aucune règle de jeu n'est écrite ici.
/// </summary>
public static class CharacterEndpoints
{
    public static IEndpointRouteBuilder MapCharacterEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/characters")
            .WithTags("Characters")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("/evaluate", EvaluateAsync)
            .WithSummary("Evaluate a build against the current ruleset without saving anything: the sheet, "
                + "or null if the build is too incomplete, and the errors, missing choices listing their options.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPost("", CreateCharacterAsync)
            .WithSummary("Create a draft character with an empty build, on the current ruleset. "
                + "The signed-in user becomes its owner.")
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapGet("", ListMyCharactersAsync)
            .WithSummary("List the signed-in user's characters, most recently updated first.");
        group.MapGet("/{characterId:guid}", GetCharacterAsync)
            .WithSummary("Get a character with its computed sheet and errors. Its owner and the members of its campaign; "
                + "notes are returned to the owner only.")
            .RequireAuthorization(CharacterPolicies.View)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return routes;
    }

    /// <summary>
    /// Avec la version courante : sans personnage, il n'y a pas d'autre version. Les champs que le serveur
    /// gère (valeurs tirées) sont pris tels quels : rien n'est enregistré, c'est un aperçu.
    /// </summary>
    private static async Task<Results<Ok<CharacterEvaluation>, ProblemHttpResult>> EvaluateAsync(
        EvaluateCharacterRequest request,
        AppDbContext db,
        RulesetCache rulesets,
        CancellationToken cancellationToken)
    {
        if (await db.RulesetVersions.CurrentIdAsync(cancellationToken) is not { } versionId)
        {
            return RulesEndpoints.NoRuleset();
        }

        var ruleset = await rulesets.GetAsync(versionId, db, cancellationToken);
        return TypedResults.Ok(CharacterEvaluator.Evaluate(request.Build, state: null, ruleset));
    }

    /// <summary>
    /// Le personnage garde la version courante des règles, même quand une version plus récente est importée :
    /// son build est toujours validé contre elle.
    /// </summary>
    private static async Task<Results<Created<CharacterDetails>, ValidationProblem, ProblemHttpResult>> CreateCharacterAsync(
        CreateCharacterRequest request,
        ClaimsPrincipal principal,
        AppDbContext db,
        RulesetCache rulesets,
        CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        if (name.Length is 0 or > Character.NameMaxLength)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["name"] = [$"The character name must contain between 1 and {Character.NameMaxLength} characters."],
            });
        }

        if (await db.RulesetVersions.CurrentIdAsync(cancellationToken) is not { } versionId)
        {
            return RulesEndpoints.NoRuleset();
        }

        // Le jeton peut encore être valide alors que le compte a été supprimé entre-temps.
        var userId = principal.GetUserId();
        if (!await db.Users.AnyAsync(u => u.Id == userId, cancellationToken))
        {
            return TypedResults.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Account not found.");
        }

        var character = new Character { OwnerId = userId, Name = name, RulesetVersionId = versionId };
        db.Characters.Add(character);
        // Version (xmin) est relue par l'INSERT ... RETURNING : la réponse la contient déjà.
        await db.SaveChangesAsync(cancellationToken);

        var details = await ToDetailsAsync(CharacterRow.From(character), db, rulesets, cancellationToken);
        return TypedResults.Created($"/api/characters/{character.Id}", details);
    }

    private static async Task<Ok<List<CharacterSummary>>> ListMyCharactersAsync(
        ClaimsPrincipal principal,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var userId = principal.GetUserId();

        // Une seule requête : la campagne vient d'une jointure à gauche. Le build est lu en entier pour en tirer
        // l'espèce et la classe : il est petit, et un joueur a peu de personnages.
        // Jointure explicite : Character n'a pas de navigation vers Campaign, inutile d'en ajouter une.
        var rows = await (
            from character in db.Characters
            where character.OwnerId == userId
            join campaign in db.Campaigns on character.CampaignId equals (Guid?)campaign.Id into campaigns
            from campaign in campaigns.DefaultIfEmpty()
            orderby character.UpdatedAt descending, character.Id descending
            select new
            {
                character.Id,
                character.Name,
                character.Status,
                character.Level,
                character.Build,
                Campaign = campaign == null ? null : new CharacterCampaign(campaign.Id, campaign.Name),
                character.UpdatedAt,
            })
            .ToListAsync(cancellationToken);

        return TypedResults.Ok(rows
            .Select(row => new CharacterSummary(
                row.Id,
                row.Name,
                row.Status,
                row.Level,
                row.Build.Species,
                // Une seule classe pour l'instant (pas de multiclassage).
                row.Build.Classes is [var firstClass, ..] ? firstClass.Class : null,
                row.Campaign,
                row.UpdatedAt))
            .ToList());
    }

    private static async Task<Results<Ok<CharacterDetails>, NotFound>> GetCharacterAsync(
        Guid characterId,
        HttpContext httpContext,
        AppDbContext db,
        RulesetCache rulesets,
        CancellationToken cancellationToken)
    {
        var isOwner = httpContext.GetCharacterAccess() == CharacterAccess.Owner;

        // isOwner est connu avant la requête : EF choisit la colonne à la traduction, et pour un autre utilisateur
        // le SQL sélectionne NULL au lieu de notes. Les notes ne quittent jamais la base pour lui.
        var character = await db.Characters
            .Where(c => c.Id == characterId)
            .Select(c => new CharacterRow(
                c.Id,
                c.Name,
                c.Status,
                c.Level,
                c.OwnerId,
                c.CampaignId,
                c.RulesetVersionId,
                c.Version,
                c.Build,
                c.State,
                isOwner ? c.Notes : null))
            .SingleOrDefaultAsync(cancellationToken);

        // Supprimé entre la vérification des droits et cette requête.
        if (character is null)
        {
            return TypedResults.NotFound();
        }

        return TypedResults.Ok(await ToDetailsAsync(character, db, rulesets, cancellationToken));
    }

    /// <summary>La fiche n'est jamais stockée : elle est recalculée à chaque lecture, avec la version du personnage.</summary>
    private static async Task<CharacterDetails> ToDetailsAsync(
        CharacterRow character,
        AppDbContext db,
        RulesetCache rulesets,
        CancellationToken cancellationToken)
    {
        var ruleset = await rulesets.GetAsync(character.RulesetVersionId, db, cancellationToken);
        var evaluation = CharacterEvaluator.Evaluate(character.Build, character.State, ruleset);

        return new CharacterDetails(
            character.Id,
            character.Name,
            character.Status,
            character.Level,
            character.OwnerId,
            character.CampaignId,
            character.Version,
            character.Build,
            character.State,
            evaluation.Sheet,
            evaluation.Errors,
            character.Notes);
    }

    /// <summary>
    /// Les colonnes d'un personnage utiles à <see cref="CharacterDetails"/>, notes comprises seulement si elles ont
    /// été sélectionnées (propriétaire). Une projection plutôt que l'entité : l'entité chargerait toujours les notes.
    /// </summary>
    private sealed record CharacterRow(
        Guid Id,
        string Name,
        CharacterStatus Status,
        int Level,
        Guid OwnerId,
        Guid? CampaignId,
        Guid RulesetVersionId,
        uint Version,
        CharacterBuild Build,
        CharacterState? State,
        string? Notes)
    {
        /// <summary>Un personnage que l'utilisateur vient de créer : il en est le propriétaire, notes comprises.</summary>
        public static CharacterRow From(Character character) => new(
            character.Id,
            character.Name,
            character.Status,
            character.Level,
            character.OwnerId,
            character.CampaignId,
            character.RulesetVersionId,
            character.Version,
            character.Build,
            character.State,
            character.Notes);
    }
}
