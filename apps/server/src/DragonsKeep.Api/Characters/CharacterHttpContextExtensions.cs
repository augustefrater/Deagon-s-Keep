namespace DragonsKeep.Api.Characters;

/// <summary>Niveau d'accès de l'utilisateur au personnage de la requête, posé par <see cref="CharacterAuthorizationHandler"/>.</summary>
internal static class CharacterHttpContextExtensions
{
    // Clé privée : rien d'autre ne peut lire ni écraser cette entrée de HttpContext.Items.
    private static readonly object _characterAccessKey = new();

    public static void SetCharacterAccess(this HttpContext httpContext, CharacterAccess access) =>
        httpContext.Items[_characterAccessKey] = access;

    /// <summary>À n'appeler que sur une route protégée par <see cref="CharacterPolicies"/>.</summary>
    public static CharacterAccess GetCharacterAccess(this HttpContext httpContext) =>
        httpContext.Items.TryGetValue(_characterAccessKey, out var access) && access is CharacterAccess characterAccess
            ? characterAccess
            : throw new InvalidOperationException(
                "No character access for this request: the route must require a CharacterPolicies policy.");
}
