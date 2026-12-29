using System.Security.Claims;
using DragonsKeep.Api.Authorization;
using DragonsKeep.Infrastructure;
using DragonsKeep.Infrastructure.Campaigns;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace DragonsKeep.Api.Campaigns;

/// <summary>
/// Vérifie le rôle de l'utilisateur dans la campagne, avec une seule requête sur campaign_members.
/// - non-membre (ou campagne inexistante) : échec avec une <see cref="NotFoundFailureReason"/>, traduit en 404 ;
/// - membre mais pas MJ, alors que la politique exige le MJ : échec simple, donc 403 ;
/// - sinon : succès.
/// </summary>
public sealed class CampaignAuthorizationHandler(AppDbContext db) : AuthorizationHandler<CampaignRoleRequirement>
{
    public const string NotMemberMessage = "The user is not a member of this campaign.";

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        CampaignRoleRequirement requirement)
    {
        // Deux façons de désigner la campagne :
        // - une route HTTP : le middleware passe le HttpContext, et campaignId est dans la route ;
        // - un appel explicite, par exemple depuis un hub SignalR où campaignId est un argument de méthode :
        //   authorizationService.AuthorizeAsync(user, campaignId, CampaignPolicies.Gm).
        var campaignId = context.Resource switch
        {
            Guid id => id,
            HttpContext httpContext when Guid.TryParse(httpContext.GetRouteValue("campaignId")?.ToString(), out var id) => id,
            _ => (Guid?)null,
        };

        // Pas de campagne ou pas d'utilisateur identifié : on ne réussit pas, sans raison particulière.
        // (Un utilisateur non connecté reçoit 401, via RequireAuthenticatedUser.)
        if (campaignId is null
            || !Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            return;
        }

        var role = await db.CampaignMembers
            .Where(m => m.CampaignId == campaignId && m.UserId == userId)
            .Select(m => (CampaignRole?)m.Role)
            .SingleOrDefaultAsync();

        if (role is null)
        {
            context.Fail(new NotFoundFailureReason(this, NotMemberMessage));
            return;
        }

        // L'endpoint retrouve ce rôle sans seconde requête (vue MJ ou vue joueurs).
        if (context.Resource is HttpContext http)
        {
            http.SetCampaignRole(role.Value);
        }

        if (requirement.RequiresGm && role != CampaignRole.Gm)
        {
            context.Fail();
            return;
        }

        context.Succeed(requirement);
    }
}
