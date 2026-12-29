using System.Security.Claims;
using DragonsKeep.Api.Authorization;
using DragonsKeep.Infrastructure;
using DragonsKeep.Infrastructure.Campaigns;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace DragonsKeep.Api.Characters;

/// <summary>
/// Calcule le niveau d'accès de l'utilisateur au personnage, en une seule requête : le propriétaire, et le rôle
/// de l'utilisateur dans la campagne du personnage (sous-requête sur campaign_members, null hors campagne).
/// - aucun accès (ou personnage inexistant) : échec avec une <see cref="NotFoundFailureReason"/>, traduit en 404 ;
/// - un accès inférieur à celui de la politique : échec simple, donc 403 ;
/// - sinon : succès.
/// </summary>
public sealed class CharacterAuthorizationHandler(AppDbContext db) : AuthorizationHandler<CharacterAccessRequirement>
{
    public const string NoAccessMessage = "The user cannot see this character.";

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        CharacterAccessRequirement requirement)
    {
        // Comme pour les campagnes : une route HTTP ({characterId}), ou un appel explicite avec l'identifiant
        // (futurs hubs SignalR) : authorizationService.AuthorizeAsync(user, characterId, CharacterPolicies.Play).
        var characterId = context.Resource switch
        {
            Guid id => id,
            HttpContext httpContext when Guid.TryParse(httpContext.GetRouteValue("characterId")?.ToString(), out var id) => id,
            _ => (Guid?)null,
        };

        if (characterId is null
            || !Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            return;
        }

        // FirstOrDefault : la clé primaire (campaign_id, user_id) garantit au plus une ligne.
        var character = await db.Characters
            .Where(c => c.Id == characterId)
            .Select(c => new
            {
                c.OwnerId,
                CampaignRole = db.CampaignMembers
                    .Where(m => m.CampaignId == c.CampaignId && m.UserId == userId)
                    .Select(m => (CampaignRole?)m.Role)
                    .FirstOrDefault(),
            })
            .SingleOrDefaultAsync();

        CharacterAccess? access = character switch
        {
            null => null,
            _ when character.OwnerId == userId => CharacterAccess.Owner,
            { CampaignRole: CampaignRole.Gm } => CharacterAccess.CampaignGm,
            { CampaignRole: CampaignRole.Player } => CharacterAccess.CampaignPlayer,
            _ => null,
        };

        if (access is null)
        {
            context.Fail(new NotFoundFailureReason(this, NoAccessMessage));
            return;
        }

        // L'endpoint retrouve ce niveau sans seconde requête (notes du propriétaire seulement).
        if (context.Resource is HttpContext http)
        {
            http.SetCharacterAccess(access.Value);
        }

        if (access < requirement.Minimum)
        {
            context.Fail();
            return;
        }

        context.Succeed(requirement);
    }
}
