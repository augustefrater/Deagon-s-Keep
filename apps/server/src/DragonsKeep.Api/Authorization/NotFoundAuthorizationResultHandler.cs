using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;

namespace DragonsKeep.Api.Authorization;

/// <summary>
/// Raison d'échec d'une ressource « invisible » : l'utilisateur n'y a aucun accès, et ne doit même pas apprendre
/// qu'elle existe (campagne dont il n'est pas membre, personnage qu'il ne peut pas voir).
/// Un type dédié plutôt qu'un message comparé : chaque handler (campagnes, personnages) pose la sienne.
/// </summary>
public sealed class NotFoundFailureReason(IAuthorizationHandler handler, string message)
    : AuthorizationFailureReason(handler, message);

/// <summary>
/// Par défaut, le middleware d'autorisation répond 403 à tout échec de politique. Quand l'échec porte une
/// <see cref="NotFoundFailureReason"/>, on répond 404, comme pour une ressource qui n'existe pas.
/// Tous les autres cas (401, 403, succès) gardent le comportement par défaut.
/// Un seul gestionnaire pour toute l'application (ASP.NET Core n'en utilise qu'un).
/// </summary>
public sealed class NotFoundAuthorizationResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _defaultHandler = new();

    public Task HandleAsync(
        RequestDelegate next,
        HttpContext context,
        AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        var isHidden = authorizeResult.Forbidden
            && authorizeResult.AuthorizationFailure?.FailureReasons.Any(reason => reason is NotFoundFailureReason) == true;

        if (isHidden)
        {
            // Corps vide : UseStatusCodePages le complète en ProblemDetails, comme un vrai 404.
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return Task.CompletedTask;
        }

        return _defaultHandler.HandleAsync(next, context, policy, authorizeResult);
    }
}
