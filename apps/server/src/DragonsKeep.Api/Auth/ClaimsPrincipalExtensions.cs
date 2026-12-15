using System.Security.Claims;

namespace DragonsKeep.Api.Auth;

internal static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// Identifiant de l'utilisateur connecté, lu dans le claim NameIdentifier du jeton.
    /// À n'appeler que sur une route qui exige l'authentification (le claim est alors toujours présent).
    /// </summary>
    public static Guid GetUserId(this ClaimsPrincipal principal) =>
        Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("The user is not authenticated."));
}
