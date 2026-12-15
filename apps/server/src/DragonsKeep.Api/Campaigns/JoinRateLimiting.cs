using System.Globalization;
using System.Security.Claims;
using System.Threading.RateLimiting;

namespace DragonsKeep.Api.Campaigns;

/// <summary>
/// Limitation de débit de POST /api/campaigns/join (section 6.3) : 10 tentatives par minute et par utilisateur,
/// puis 429. Avec ~8,5 × 10^11 codes possibles, essayer des codes au hasard devient impraticable.
/// </summary>
public static class JoinRateLimiting
{
    public const string PolicyName = "CampaignJoin";

    public const int PermitLimit = 10;

    public static IServiceCollection AddJoinRateLimiting(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            // Par défaut le rate limiter répond 503 ; 429 (Too Many Requests) est le code attendu.
            // Le corps vide est complété en ProblemDetails par UseStatusCodePages.
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = (context, _) =>
            {
                // Indique au client combien de secondes attendre avant de réessayer.
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
                }

                return ValueTask.CompletedTask;
            };

            // Une fenêtre fixe par utilisateur : le compteur est indexé par son identifiant.
            // La route exige un utilisateur connecté et le rate limiter est placé après l'autorisation,
            // donc l'identifiant est toujours présent ici.
            options.AddPolicy(PolicyName, httpContext => RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty,
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = PermitLimit,
                    Window = TimeSpan.FromMinutes(1),
                    // Pas de file d'attente : au-delà de la limite, refus immédiat.
                    QueueLimit = 0,
                }));
        });
}
