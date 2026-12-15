using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;

namespace DragonsKeep.Api.Campaigns;

/// <summary>
/// Par défaut, le middleware d'autorisation répond 403 à tout échec de politique.
/// Pour ne pas révéler qu'une campagne existe, un non-membre reçoit 404 à la place :
/// on reconnaît ce cas à la raison d'échec posée par <see cref="CampaignAuthorizationHandler"/>.
/// Tous les autres cas (401, 403, succès) gardent le comportement par défaut.
/// </summary>
public sealed class CampaignAuthorizationResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _defaultHandler = new();

    public Task HandleAsync(
        RequestDelegate next,
        HttpContext context,
        AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        var isNotMember = authorizeResult.Forbidden
            && authorizeResult.AuthorizationFailure?.FailureReasons.Any(reason =>
                reason.Handler is CampaignAuthorizationHandler
                && reason.Message == CampaignAuthorizationHandler.NotMemberMessage) == true;

        if (isNotMember)
        {
            // Corps vide : UseStatusCodePages le complète en ProblemDetails, comme un vrai 404.
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return Task.CompletedTask;
        }

        return _defaultHandler.HandleAsync(next, context, policy, authorizeResult);
    }
}
