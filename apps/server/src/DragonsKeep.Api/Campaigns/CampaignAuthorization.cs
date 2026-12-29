using Microsoft.AspNetCore.Authorization;

namespace DragonsKeep.Api.Campaigns;

/// <summary>
/// Noms des politiques d'autorisation liées à une campagne. Toute route qui contient {campaignId}
/// (campagnes, personnages d'une campagne, et plus tard cartes...) peut les utiliser telles quelles.
/// </summary>
public static class CampaignPolicies
{
    /// <summary>L'utilisateur est membre de la campagne (MJ ou joueur).</summary>
    public const string Member = "CampaignMember";

    /// <summary>L'utilisateur est le MJ de la campagne.</summary>
    public const string Gm = "CampaignGm";
}

/// <summary>Exigence vérifiée par <see cref="CampaignAuthorizationHandler"/>.</summary>
public sealed record CampaignRoleRequirement(bool RequiresGm) : IAuthorizationRequirement;

public static class CampaignAuthorizationSetup
{
    public static IServiceCollection AddCampaignAuthorization(this IServiceCollection services)
    {
        services.AddAuthorizationBuilder()
            .AddPolicy(CampaignPolicies.Member, policy => policy
                .RequireAuthenticatedUser()
                .AddRequirements(new CampaignRoleRequirement(RequiresGm: false)))
            .AddPolicy(CampaignPolicies.Gm, policy => policy
                .RequireAuthenticatedUser()
                .AddRequirements(new CampaignRoleRequirement(RequiresGm: true)));

        // Scoped : le handler interroge la base via AppDbContext, qui est scoped.
        // Le 404 des non-membres est rendu par NotFoundAuthorizationResultHandler, commun aux personnages (Program.cs).
        services.AddScoped<IAuthorizationHandler, CampaignAuthorizationHandler>();

        return services;
    }
}
