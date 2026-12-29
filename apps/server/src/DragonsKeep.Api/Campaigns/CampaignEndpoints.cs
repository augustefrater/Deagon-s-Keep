using System.Security.Claims;
using DragonsKeep.Api.Auth;
using DragonsKeep.Infrastructure;
using DragonsKeep.Infrastructure.Campaigns;
using DragonsKeep.Infrastructure.Rules;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DragonsKeep.Api.Campaigns;

/// <summary>Campagnes : création, consultation, liste, suppression.</summary>
public static class CampaignEndpoints
{
    public static IEndpointRouteBuilder MapCampaignEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/campaigns")
            .WithTags("Campaigns")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("", CreateCampaignAsync)
            .WithSummary("Create a campaign. The signed-in user becomes its game master.");
        group.MapGet("", ListMyCampaignsAsync)
            .WithSummary("List the signed-in user's campaigns, split between those they run (gm) and those they play in (player).");
        group.MapPost("/join", JoinCampaignAsync)
            .WithSummary("Join a campaign as a player with an invite code. Limited to 10 attempts per minute.")
            .RequireRateLimiting(JoinRateLimiting.PolicyName)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
        group.MapGet("/{campaignId:guid}", GetCampaignAsync)
            .WithSummary("Get a campaign and its members. Members only.")
            .RequireAuthorization(CampaignPolicies.Member)
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapDelete("/{campaignId:guid}", DeleteCampaignAsync)
            .WithSummary("Delete a campaign permanently, with its memberships. Its characters are detached and stay with "
                + "their owners. Game master only.")
            .RequireAuthorization(CampaignPolicies.Gm)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return routes;
    }

    private static async Task<Results<Created<CampaignDetails>, ValidationProblem, ProblemHttpResult>> CreateCampaignAsync(
        CreateCampaignRequest request,
        ClaimsPrincipal principal,
        AppDbContext db)
    {
        var name = request.Name.Trim();
        if (name.Length is 0 or > Campaign.NameMaxLength)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["name"] = [$"The campaign name must contain between 1 and {Campaign.NameMaxLength} characters."],
            });
        }

        // Le jeton peut encore être valide alors que le compte a été supprimé entre-temps.
        var user = await db.Users.FindAsync(principal.GetUserId());
        if (user is null)
        {
            return TypedResults.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Account not found.");
        }

        // La campagne garde la version courante des règles, même quand une version plus récente est importée.
        var campaign = new Campaign { Name = name, RulesetVersionId = await db.RulesetVersions.CurrentIdAsync() };
        campaign.Members.Add(new CampaignMember { User = user, Role = CampaignRole.Gm });
        db.Campaigns.Add(campaign);

        // Un seul SaveChangesAsync = une seule transaction : la campagne n'existe jamais sans son MJ.
        await db.SaveChangesAsync();

        var gm = campaign.Members[0];
        return TypedResults.Created(
            $"/api/campaigns/{campaign.Id}",
            new CampaignDetails(
                campaign.Id,
                campaign.Name,
                CampaignRole.Gm,
                campaign.CreatedAt,
                [new CampaignMemberResponse(user.Id, user.DisplayName, gm.Role, gm.CreatedAt)]));
    }

    private static async Task<Ok<MyCampaigns>> ListMyCampaignsAsync(ClaimsPrincipal principal, AppDbContext db)
    {
        var userId = principal.GetUserId();

        // Une seule requête SQL (point d'extension 4) : le nombre de joueurs est une sous-requête
        // dans le SELECT, rien n'est chargé en mémoire et il n'y a pas de requête par campagne.
        // lastPlayedAt ou un nombre de personnages s'ajouteront ici, en une ligne chacun.
        // Jointure explicite : CampaignMember n'a pas de navigation vers Campaign, inutile d'en ajouter une.
        var summaries = await (
            from membership in db.CampaignMembers
            where membership.UserId == userId
            join campaign in db.Campaigns on membership.CampaignId equals campaign.Id
            orderby campaign.CreatedAt descending, campaign.Id descending
            select new CampaignSummary(
                campaign.Id,
                campaign.Name,
                membership.Role,
                campaign.Members.Count(member => member.Role == CampaignRole.Player),
                campaign.CreatedAt))
            .ToListAsync();

        // Le tri est fait par la base ; on ne fait ici que répartir le résultat, qui garde son ordre.
        return TypedResults.Ok(new MyCampaigns(
            [.. summaries.Where(s => s.Role == CampaignRole.Gm)],
            [.. summaries.Where(s => s.Role == CampaignRole.Player)]));
    }

    private static async Task<Results<Ok<CampaignDetails>, NotFound>> GetCampaignAsync(
        Guid campaignId,
        HttpContext httpContext,
        AppDbContext db)
    {
        // Une seule requête SQL : la campagne et ses membres (nom affiché, jamais l'email).
        var campaign = await db.Campaigns
            .Where(c => c.Id == campaignId)
            .Select(c => new
            {
                c.Id,
                c.Name,
                c.CreatedAt,
                Members = c.Members
                    .OrderBy(m => m.CreatedAt)
                    .Select(m => new CampaignMemberResponse(m.UserId, m.User.DisplayName, m.Role, m.CreatedAt))
                    .ToList(),
            })
            .SingleOrDefaultAsync();

        // Supprimée entre la vérification des droits et cette requête.
        if (campaign is null)
        {
            return TypedResults.NotFound();
        }

        return TypedResults.Ok(new CampaignDetails(
            campaign.Id,
            campaign.Name,
            httpContext.GetCampaignRole(),
            campaign.CreatedAt,
            campaign.Members));
    }

    private static async Task<Results<NoContent, NotFound>> DeleteCampaignAsync(Guid campaignId, AppDbContext db)
    {
        // Un seul DELETE SQL, sans charger la campagne. Seule la ligne de campaigns est supprimée :
        // membres (et plus tard invitations, cartes, sessions) partent par ON DELETE CASCADE (point d'extension 3).
        // Les personnages, eux, sont détachés (ON DELETE SET NULL) : ils appartiennent à leurs joueurs.
        var deleted = await db.Campaigns
            .Where(c => c.Id == campaignId)
            .ExecuteDeleteAsync();

        // 0 ligne : la campagne a été supprimée entre la vérification des droits et cette requête.
        return deleted == 0 ? TypedResults.NotFound() : TypedResults.NoContent();
    }

    private static async Task<Results<Ok<CampaignSummary>, ProblemHttpResult>> JoinCampaignAsync(
        JoinCampaignRequest request,
        ClaimsPrincipal principal,
        AppDbContext db,
        TimeProvider timeProvider)
    {
        var userId = principal.GetUserId();
        var code = InviteCodes.Normalize(request.Code);
        var now = timeProvider.GetUtcNow();

        // Inconnu, expiré ou révoqué : même réponse dans les trois cas, pour ne rien apprendre à qui devine des codes.
        var campaignId = await db.CampaignInvites
            .Where(i => i.Code == code && i.RevokedAt == null && i.ExpiresAt > now)
            .Select(i => (Guid?)i.CampaignId)
            .SingleOrDefaultAsync();
        if (campaignId is null)
        {
            return InvalidInviteCode();
        }

        // Le jeton peut encore être valide alors que le compte a été supprimé entre-temps.
        if (!await db.Users.AnyAsync(u => u.Id == userId))
        {
            return TypedResults.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Account not found.");
        }

        // Cas courant (y compris le MJ qui saisit son propre code) : une réponse claire, sans passer par une exception.
        if (await db.CampaignMembers.AnyAsync(m => m.CampaignId == campaignId && m.UserId == userId))
        {
            return AlreadyMember();
        }

        db.CampaignMembers.Add(new CampaignMember { CampaignId = campaignId.Value, UserId = userId, Role = CampaignRole.Player });
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Deux requêtes simultanées du même utilisateur : la clé primaire (campaign_id, user_id) bloque la seconde.
            return AlreadyMember();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            // La campagne a été supprimée entre la lecture du code et l'insertion : le code n'est plus valide.
            return InvalidInviteCode();
        }

        // Même projection que la liste « mes campagnes », pour une seule campagne.
        var summary = await db.Campaigns
            .Where(c => c.Id == campaignId)
            .Select(c => new CampaignSummary(
                c.Id,
                c.Name,
                CampaignRole.Player,
                c.Members.Count(member => member.Role == CampaignRole.Player),
                c.CreatedAt))
            .SingleOrDefaultAsync();

        return summary is null ? InvalidInviteCode() : TypedResults.Ok(summary);
    }

    private static ProblemHttpResult InvalidInviteCode() =>
        TypedResults.Problem(statusCode: StatusCodes.Status404NotFound, title: "Invalid or expired invite code.");

    private static ProblemHttpResult AlreadyMember() =>
        TypedResults.Problem(statusCode: StatusCodes.Status409Conflict, title: "You are already a member of this campaign.");
}
