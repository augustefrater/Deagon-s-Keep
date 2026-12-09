using Microsoft.AspNetCore.Identity;

namespace DragonsKeep.Infrastructure.Identity;

/// <summary>
/// Compte utilisateur (table identity.users).
/// Le rôle MJ ou joueur n'est pas ici : il dépend de la campagne (campaign.campaign_members).
/// </summary>
public sealed class AppUser : IdentityUser<Guid>, IHasTimestamps
{
    public const int DisplayNameMaxLength = 50;

    public AppUser()
    {
        // UUID v7 généré côté application : triable par date et impossible à deviner.
        Id = Guid.CreateVersion7();
    }

    public required string DisplayName { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
