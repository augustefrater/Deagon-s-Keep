using DragonsKeep.Infrastructure.Identity;

namespace DragonsKeep.Api.Account;

public sealed record AccountResponse(Guid Id, string Email, string DisplayName)
{
    // Email est nullable dans IdentityUser, mais toujours renseigné chez nous (obligatoire à l'inscription).
    public static AccountResponse From(AppUser user) => new(user.Id, user.Email!, user.DisplayName);
}

public sealed record UpdateProfileRequest(string DisplayName);

public sealed record ChangeEmailRequest(string NewEmail, string CurrentPassword);

public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public sealed record DeleteAccountRequest(string CurrentPassword);
