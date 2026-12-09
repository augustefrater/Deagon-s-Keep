using DragonsKeep.Api.Account;
using DragonsKeep.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace DragonsKeep.Api.Auth;

/// <summary>Inscription, connexion et renouvellement des jetons. Routes publiques.</summary>
public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/auth").WithTags("Auth");

        group.MapPost("/register", RegisterAsync)
            .WithSummary("Create an account.");
        group.MapPost("/login", LoginAsync)
            .WithSummary("Sign in with email and password. Returns an access token and a refresh token.")
            .Produces<AccessTokenResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        group.MapPost("/refresh", RefreshAsync)
            .WithSummary("Exchange a refresh token for a new pair of tokens.")
            .Produces<AccessTokenResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        return routes;
    }

    private static async Task<Results<Created<AccountResponse>, ValidationProblem>> RegisterAsync(
        RegisterRequest request,
        UserManager<AppUser> userManager)
    {
        if (AccountValidation.ValidateDisplayName(request.DisplayName) is { } invalidDisplayName)
        {
            return invalidDisplayName;
        }

        // L'email sert aussi d'identifiant (UserName) : un seul identifiant à retenir.
        var user = new AppUser
        {
            UserName = request.Email,
            Email = request.Email,
            DisplayName = request.DisplayName.Trim(),
        };

        // Identity valide l'email (format, unicité) et le mot de passe, puis le hache.
        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            return result.ToValidationProblem();
        }

        return TypedResults.Created("/api/account", AccountResponse.From(user));
    }

    private static async Task<Results<SignInHttpResult, ProblemHttpResult>> LoginAsync(
        LoginRequest request,
        UserManager<AppUser> userManager,
        SignInManager<AppUser> signInManager)
    {
        var user = await userManager.FindByEmailAsync(request.Email);
        if (user is null)
        {
            return InvalidCredentials();
        }

        // lockoutOnFailure : chaque échec compte ; au-delà de MaxFailedSignInAttempts, le compte est
        // verrouillé et même le bon mot de passe est refusé jusqu'à la fin du verrouillage.
        var result = await signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            // Même réponse pour un compte verrouillé que pour un mauvais mot de passe ou un email inconnu :
            // la réponse ne doit pas révéler qu'un compte existe.
            return InvalidCredentials();
        }

        return await IssueTokensAsync(signInManager, user);
    }

    private static async Task<Results<SignInHttpResult, ProblemHttpResult>> RefreshAsync(
        RefreshRequest request,
        SignInManager<AppUser> signInManager,
        IOptionsMonitor<BearerTokenOptions> bearerTokenOptions,
        TimeProvider timeProvider)
    {
        var refreshTokenProtector = bearerTokenOptions.Get(IdentityConstants.BearerScheme).RefreshTokenProtector;
        var ticket = refreshTokenProtector.Unprotect(request.RefreshToken);

        // Refusé si le jeton est illisible ou expiré, ou si le security stamp a changé depuis son émission
        // (mot de passe ou email modifié, compte supprimé).
        if (ticket?.Properties.ExpiresUtc is not { } expiresUtc
            || timeProvider.GetUtcNow() >= expiresUtc
            || await signInManager.ValidateSecurityStampAsync(ticket.Principal) is not { } user)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Invalid or expired refresh token.");
        }

        return await IssueTokensAsync(signInManager, user);
    }

    /// <summary>
    /// Émet une nouvelle paire de jetons pour l'utilisateur : le gestionnaire BearerToken écrit
    /// lui-même la réponse JSON (<see cref="AccessTokenResponse"/>).
    /// </summary>
    internal static async Task<SignInHttpResult> IssueTokensAsync(SignInManager<AppUser> signInManager, AppUser user)
    {
        var principal = await signInManager.CreateUserPrincipalAsync(user);
        return TypedResults.SignIn(principal, authenticationScheme: IdentityConstants.BearerScheme);
    }

    private static ProblemHttpResult InvalidCredentials() =>
        TypedResults.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Invalid email or password.");
}
