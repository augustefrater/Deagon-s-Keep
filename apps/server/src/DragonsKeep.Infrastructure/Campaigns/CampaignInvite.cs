namespace DragonsKeep.Infrastructure.Campaigns;

/// <summary>
/// Code d'invitation à une campagne (table campaign.campaign_invites).
/// Réutilisable par plusieurs joueurs jusqu'à <see cref="ExpiresAt"/> ou <see cref="RevokedAt"/>.
/// </summary>
public sealed class CampaignInvite : IHasTimestamps
{
    public const int CodeLength = 8;

    public Guid Id { get; init; } = Guid.CreateVersion7();

    public Guid CampaignId { get; set; }

    public required string Code { get; init; }

    // Le MJ qui a créé l'invitation.
    public Guid CreatedBy { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }

    // Révoquer = poser cette date. La ligne n'est jamais supprimée (sauf avec sa campagne).
    public DateTimeOffset? RevokedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
