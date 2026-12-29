using Microsoft.AspNetCore.Authorization;

namespace DragonsKeep.Api.Characters;

/// <summary>Noms des politiques d'autorisation des routes qui contiennent {characterId}.</summary>
public static class CharacterPolicies
{
    /// <summary>Lire le personnage : son propriétaire, ou un membre de sa campagne (MJ ou joueur).</summary>
    public const string View = "CharacterView";

    /// <summary>Agir sur l'état de jeu : le propriétaire ou le MJ de sa campagne.</summary>
    public const string Play = "CharacterPlay";

    /// <summary>Modifier ou supprimer le personnage : son propriétaire seulement.</summary>
    public const string Own = "CharacterOwn";
}

/// <summary>
/// Niveau d'accès d'un utilisateur à un personnage, dans l'ordre croissant : chaque niveau a les droits du
/// précédent. Pas de valeur « aucun » : sans accès, le personnage est invisible (404).
/// </summary>
public enum CharacterAccess
{
    /// <summary>Un autre joueur de la campagne du personnage.</summary>
    CampaignPlayer,

    /// <summary>Le MJ de la campagne du personnage.</summary>
    CampaignGm,

    Owner,
}

/// <summary>Exigence vérifiée par <see cref="CharacterAuthorizationHandler"/> : au moins ce niveau d'accès.</summary>
public sealed record CharacterAccessRequirement(CharacterAccess Minimum) : IAuthorizationRequirement;

public static class CharacterAuthorizationSetup
{
    public static IServiceCollection AddCharacterAuthorization(this IServiceCollection services)
    {
        services.AddAuthorizationBuilder()
            .AddPolicy(CharacterPolicies.View, policy => policy
                .RequireAuthenticatedUser()
                .AddRequirements(new CharacterAccessRequirement(CharacterAccess.CampaignPlayer)))
            .AddPolicy(CharacterPolicies.Play, policy => policy
                .RequireAuthenticatedUser()
                .AddRequirements(new CharacterAccessRequirement(CharacterAccess.CampaignGm)))
            .AddPolicy(CharacterPolicies.Own, policy => policy
                .RequireAuthenticatedUser()
                .AddRequirements(new CharacterAccessRequirement(CharacterAccess.Owner)));

        // Scoped : le handler interroge la base via AppDbContext, qui est scoped.
        services.AddScoped<IAuthorizationHandler, CharacterAuthorizationHandler>();

        return services;
    }
}
