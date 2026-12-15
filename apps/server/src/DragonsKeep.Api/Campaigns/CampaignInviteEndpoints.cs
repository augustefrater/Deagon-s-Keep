using System.Security.Claims;
using DragonsKeep.Api.Auth;
using DragonsKeep.Infrastructure;
using DragonsKeep.Infrastructure.Campaigns;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace DragonsKeep.Api.Campaigns;

/// <summary>Invitations d'une campagne : création, liste des actives, révocation. MJ seulement.</summary>
public static class CampaignInviteEndpoints
{
    public static IEndpointRouteBuilder MapCampaignInviteEndpoints(this IEndpointRouteBuilder routes)
    {
        // La politique Gm s'applique à tout le groupe : joueur → 403, non-membre → 404.
        var group = routes.MapGroup("/api/campaigns/{campaignId:guid}/invites")
            .WithTags("Campaigns")
            .RequireAuthorization(CampaignPolicies.Gm)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateInviteAsync)
            .WithSummary("Create an invite code, valid for 7 days and usable by several players. Game master only.");
        group.MapGet("", ListActiveInvitesAsync)
            .WithSummary("List the campaign's active invites (neither expired nor revoked). Game master only.");
        group.MapDelete("/{inviteId:guid}", RevokeInviteAsync)
            .WithSummary("Revoke an invite: its code stops working. Game master only.");

        return routes;
    }

    private static async Task<Created<CampaignInviteResponse>> CreateInviteAsync(
        Guid campaignId,
        ClaimsPrincipal principal,
        AppDbContext db,
        TimeProvider timeProvider)
    {
        var invite = new CampaignInvite
        {
            CampaignId = campaignId,
            Code = InviteCodes.Generate(),
            CreatedBy = principal.GetUserId(),
            ExpiresAt = timeProvider.GetUtcNow() + InviteCodes.Lifetime,
        };
        db.CampaignInvites.Add(invite);
        await db.SaveChangesAsync();

        // Pas d'en-tête Location : il n'existe pas de route qui renvoie une seule invitation.
        return TypedResults.Created((string?)null, CampaignInviteResponse.From(invite));
    }

    private static async Task<Ok<List<CampaignInviteResponse>>> ListActiveInvitesAsync(
        Guid campaignId,
        AppDbContext db,
        TimeProvider timeProvider)
    {
        var now = timeProvider.GetUtcNow();
        var invites = await db.CampaignInvites
            .Where(i => i.CampaignId == campaignId && i.RevokedAt == null && i.ExpiresAt > now)
            .OrderByDescending(i => i.CreatedAt)
            .Select(i => new CampaignInviteResponse(i.Id, i.Code, i.ExpiresAt, i.CreatedAt))
            .ToListAsync();

        return TypedResults.Ok(invites);
    }

    private static async Task<Results<NoContent, NotFound>> RevokeInviteAsync(
        Guid campaignId,
        Guid inviteId,
        AppDbContext db,
        TimeProvider timeProvider)
    {
        // Le filtre sur campaignId empêche de révoquer, depuis sa campagne, l'invitation d'une autre.
        var invite = await db.CampaignInvites
            .SingleOrDefaultAsync(i => i.Id == inviteId && i.CampaignId == campaignId);
        if (invite is null)
        {
            return TypedResults.NotFound();
        }

        // Idempotent : révoquer deux fois renvoie 204 et garde la date de la première révocation.
        // Chargement + SaveChangesAsync plutôt qu'ExecuteUpdateAsync, pour que UpdatedAt soit rempli.
        if (invite.RevokedAt is null)
        {
            invite.RevokedAt = timeProvider.GetUtcNow();
            await db.SaveChangesAsync();
        }

        return TypedResults.NoContent();
    }
}
