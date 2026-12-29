using System.Security.Claims;
using DragonsKeep.Api.Auth;
using DragonsKeep.Infrastructure;
using DragonsKeep.Infrastructure.Campaigns;
using DragonsKeep.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DragonsKeep.Api.Account;

/// <summary>
/// Compte de l'utilisateur connecté : consultation, modification, suppression.
/// Les actions sensibles (email, mot de passe, suppression) redemandent le mot de passe actuel :
/// un jeton volé ne suffit pas à prendre le contrôle du compte.
/// </summary>
public static class AccountEndpoints
{
    public static IEndpointRouteBuilder MapAccountEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/account")
            .WithTags("Account")
            .RequireAuthorization()
            // Sans jeton valide, ou si le compte a été supprimé depuis l'émission du jeton.
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("", GetAccountAsync)
            .WithSummary("Get the signed-in user's account.");
        group.MapPatch("", UpdateProfileAsync)
            .WithSummary("Update the display name.");
        group.MapPut("/email", ChangeEmailAsync)
            .WithSummary("Change the email. Signs out other sessions and returns new tokens.")
            .Produces<AccessTokenResponse>();
        group.MapPut("/password", ChangePasswordAsync)
            .WithSummary("Change the password. Signs out other sessions and returns new tokens.")
            .Produces<AccessTokenResponse>();
        group.MapDelete("", DeleteAccountAsync)
            .WithSummary("Delete the account permanently, with the user's characters. Campaigns where the user is the game master "
                + "are deleted too, and the other players keep their characters; campaigns where they are a player continue without them.");

        return routes;
    }

    private static async Task<Results<Ok<AccountResponse>, ProblemHttpResult>> GetAccountAsync(
        ClaimsPrincipal principal,
        UserManager<AppUser> userManager)
    {
        // GetUserAsync lit l'identifiant dans le claim NameIdentifier du jeton.
        var user = await userManager.GetUserAsync(principal);
        if (user is null)
        {
            return AccountNotFound();
        }

        return TypedResults.Ok(AccountResponse.From(user));
    }

    private static async Task<Results<Ok<AccountResponse>, ValidationProblem, ProblemHttpResult>> UpdateProfileAsync(
        UpdateProfileRequest request,
        ClaimsPrincipal principal,
        UserManager<AppUser> userManager)
    {
        var user = await userManager.GetUserAsync(principal);
        if (user is null)
        {
            return AccountNotFound();
        }

        if (AccountValidation.ValidateDisplayName(request.DisplayName) is { } invalidDisplayName)
        {
            return invalidDisplayName;
        }

        user.DisplayName = request.DisplayName.Trim();
        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            return result.ToValidationProblem();
        }

        return TypedResults.Ok(AccountResponse.From(user));
    }

    private static async Task<Results<SignInHttpResult, ValidationProblem, ProblemHttpResult>> ChangeEmailAsync(
        ChangeEmailRequest request,
        ClaimsPrincipal principal,
        UserManager<AppUser> userManager,
        SignInManager<AppUser> signInManager)
    {
        var user = await userManager.GetUserAsync(principal);
        if (user is null)
        {
            return AccountNotFound();
        }

        if (!await IsCurrentPasswordValidAsync(signInManager, user, request.CurrentPassword))
        {
            return WrongCurrentPassword();
        }

        // Sans envoi d'email, le changement est immédiat (pas de lien de confirmation).
        // L'email sert aussi d'identifiant (UserName) : on change les deux. Identity vérifie l'unicité.
        var result = await userManager.SetEmailAsync(user, request.NewEmail);
        if (result.Succeeded)
        {
            result = await userManager.SetUserNameAsync(user, request.NewEmail);
        }

        if (!result.Succeeded)
        {
            return result.ToValidationProblem();
        }

        // Le security stamp a changé : les jetons de rafraîchissement des autres sessions sont révoqués.
        // L'appelant reçoit une nouvelle paire de jetons pour rester connecté.
        return await AuthEndpoints.IssueTokensAsync(signInManager, user);
    }

    private static async Task<Results<SignInHttpResult, ValidationProblem, ProblemHttpResult>> ChangePasswordAsync(
        ChangePasswordRequest request,
        ClaimsPrincipal principal,
        UserManager<AppUser> userManager,
        SignInManager<AppUser> signInManager)
    {
        var user = await userManager.GetUserAsync(principal);
        if (user is null)
        {
            return AccountNotFound();
        }

        if (!await IsCurrentPasswordValidAsync(signInManager, user, request.CurrentPassword))
        {
            return WrongCurrentPassword();
        }

        // Valide le nouveau mot de passe (longueur...), le hache et change le security stamp.
        var result = await userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            return result.ToValidationProblem();
        }

        return await AuthEndpoints.IssueTokensAsync(signInManager, user);
    }

    private static async Task<Results<NoContent, ValidationProblem, ProblemHttpResult>> DeleteAccountAsync(
        // [FromBody] est obligatoire : sur un DELETE, les Minimal APIs ne lisent pas le corps par défaut.
        [FromBody] DeleteAccountRequest request,
        ClaimsPrincipal principal,
        UserManager<AppUser> userManager,
        SignInManager<AppUser> signInManager,
        AppDbContext db)
    {
        var user = await userManager.GetUserAsync(principal);
        if (user is null)
        {
            return AccountNotFound();
        }

        if (!await IsCurrentPasswordValidAsync(signInManager, user, request.CurrentPassword))
        {
            return WrongCurrentPassword();
        }

        // Une campagne a exactement un MJ : supprimer son compte sans ses campagnes les laisserait sans MJ.
        // Les deux suppressions forment une seule transaction : soit tout part, soit rien.
        // UserManager utilise le même AppDbContext (scoped), donc la même transaction.
        await using var transaction = await db.Database.BeginTransactionAsync();

        // Seules les lignes de campaigns sont supprimées ; leurs membres partent par ON DELETE CASCADE.
        await db.Campaigns
            .Where(c => c.Members.Any(m => m.UserId == user.Id && m.Role == CampaignRole.Gm))
            .ExecuteDeleteAsync();

        // Ses adhésions comme joueur partent aussi par cascade : ces campagnes continuent sans lui.
        var result = await userManager.DeleteAsync(user);
        if (!result.Succeeded)
        {
            // Pas de commit : la transaction est annulée à sa libération, les campagnes sont conservées.
            return result.ToValidationProblem();
        }

        await transaction.CommitAsync();
        return TypedResults.NoContent();
    }

    /// <summary>
    /// Vérifie le mot de passe actuel en comptant les échecs pour le verrouillage,
    /// comme au login : on ne peut pas deviner le mot de passe en boucle avec un jeton volé.
    /// </summary>
    private static async Task<bool> IsCurrentPasswordValidAsync(
        SignInManager<AppUser> signInManager,
        AppUser user,
        string currentPassword)
    {
        var result = await signInManager.CheckPasswordSignInAsync(user, currentPassword, lockoutOnFailure: true);
        return result.Succeeded;
    }

    // Le jeton est valide mais le compte n'existe plus (supprimé depuis l'émission du jeton).
    private static ProblemHttpResult AccountNotFound() =>
        TypedResults.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Account not found.");

    private static ValidationProblem WrongCurrentPassword() =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]>
        {
            ["currentPassword"] = ["The current password is incorrect, or the account is temporarily locked."],
        });
}
