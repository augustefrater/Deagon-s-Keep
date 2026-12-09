using DragonsKeep.Infrastructure;
using DragonsKeep.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace DragonsKeep.Api.Auth;

public static class AuthSetup
{
    public const int MaxFailedSignInAttempts = 5;

    /// <summary>
    /// Authentification par jeton bearer, identique pour le web et le mobile, adossée à ASP.NET Core Identity.
    /// </summary>
    public static IServiceCollection AddAppAuthentication(this IServiceCollection services)
    {
        // Un seul mode : le client envoie « Authorization: Bearer <jeton> ».
        // Pas de cookie, donc pas de CSRF possible, et rien ne dépend de SameSite
        // (le front web et l'API sont sur des sites différents).
        // Les jetons sont opaques, chiffrés par Data Protection (ce ne sont pas des JWT).
        services.AddAuthentication(IdentityConstants.BearerScheme)
            .AddBearerToken(IdentityConstants.BearerScheme, options =>
            {
                // Un jeton d'accès n'est pas révocable avant son expiration : on garde une durée courte.
                options.BearerTokenExpiration = TimeSpan.FromMinutes(15);
                // Le jeton de rafraîchissement, lui, est invalidé dès que le security stamp change
                // (mot de passe ou email modifié, compte supprimé).
                options.RefreshTokenExpiration = TimeSpan.FromDays(14);
            });
        services.AddAuthorization();

        services.AddIdentityCore<AppUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                // L'email sert d'identifiant de connexion (UserName = Email) : on accepte tous ses caractères.
                options.User.AllowedUserNameCharacters = string.Empty;

                // Recommandations NIST SP 800-63B : une longueur minimale, pas de règles de composition.
                options.Password.RequiredLength = 8;
                options.Password.RequiredUniqueChars = 1;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;

                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = MaxFailedSignInAttempts;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);

                // TODO : aucun email n'est envoyé pour l'instant, donc l'adresse n'est jamais confirmée.
                // Passer à true quand un vrai service d'envoi sera branché (avec les routes de confirmation).
                options.SignIn.RequireConfirmedEmail = false;
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddSignInManager();

        return services;
    }
}
