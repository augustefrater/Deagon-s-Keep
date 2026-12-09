using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;

namespace DragonsKeep.Api.Auth;

internal static class IdentityResultExtensions
{
    /// <summary>
    /// Convertit les erreurs d'Identity en ProblemDetails de validation (400).
    /// La clé est le code d'erreur Identity (DuplicateEmail, PasswordTooShort...), que les clients peuvent traduire.
    /// </summary>
    public static ValidationProblem ToValidationProblem(this IdentityResult result) =>
        TypedResults.ValidationProblem(result.Errors
            .GroupBy(error => error.Code)
            .ToDictionary(group => group.Key, group => group.Select(error => error.Description).ToArray()));
}
