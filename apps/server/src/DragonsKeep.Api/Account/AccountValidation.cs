using DragonsKeep.Infrastructure.Identity;
using Microsoft.AspNetCore.Http.HttpResults;

namespace DragonsKeep.Api.Account;

internal static class AccountValidation
{
    /// <summary>Renvoie une erreur 400 si le nom affiché, une fois les espaces retirés, est vide ou trop long.</summary>
    public static ValidationProblem? ValidateDisplayName(string displayName)
    {
        var length = displayName.Trim().Length;
        if (length is > 0 and <= AppUser.DisplayNameMaxLength)
        {
            return null;
        }

        return TypedResults.ValidationProblem(new Dictionary<string, string[]>
        {
            ["displayName"] = [$"The display name must contain between 1 and {AppUser.DisplayNameMaxLength} characters."],
        });
    }
}
