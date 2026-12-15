using DragonsKeep.Infrastructure.Identity;

namespace DragonsKeep.Infrastructure.Campaigns;

/// <summary>
/// Appartenance d'un utilisateur à une campagne, avec son rôle (table campaign.campaign_members).
/// CreatedAt est la date d'arrivée dans la campagne.
/// </summary>
public sealed class CampaignMember : IHasTimestamps
{
    public Guid CampaignId { get; set; }

    public Guid UserId { get; set; }

    public AppUser User { get; set; } = null!;

    public CampaignRole Role { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
