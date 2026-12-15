using DragonsKeep.Infrastructure.Campaigns;

namespace DragonsKeep.Api.Campaigns;

/// <summary>
/// Rôle de l'utilisateur dans la campagne de la requête, posé par <see cref="CampaignAuthorizationHandler"/>.
/// Point de départ des projections par audience : Gm → vue MJ, Player → vue joueurs filtrée.
/// </summary>
internal static class CampaignHttpContextExtensions
{
    // Clé privée : rien d'autre ne peut lire ni écraser cette entrée de HttpContext.Items.
    private static readonly object _campaignRoleKey = new();

    public static void SetCampaignRole(this HttpContext httpContext, CampaignRole role) =>
        httpContext.Items[_campaignRoleKey] = role;

    /// <summary>À n'appeler que sur une route protégée par <see cref="CampaignPolicies"/>.</summary>
    public static CampaignRole GetCampaignRole(this HttpContext httpContext) =>
        httpContext.Items.TryGetValue(_campaignRoleKey, out var role) && role is CampaignRole campaignRole
            ? campaignRole
            : throw new InvalidOperationException(
                "No campaign role for this request: the route must require a CampaignPolicies policy.");
}
