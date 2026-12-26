namespace DragonsKeep.Infrastructure.Campaigns;

/// <summary>Campagne (table campaign.campaigns). Son MJ et ses joueurs sont dans <see cref="Members"/>.</summary>
public sealed class Campaign : IHasTimestamps
{
    public const int NameMaxLength = 100;

    // UUID v7 généré côté application : triable par date et impossible à deviner.
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required string Name { get; set; }

    /// <summary>
    /// Version des règles de la campagne : la version courante à sa création (clé étrangère vers
    /// rules.ruleset_versions). Nullable pour les campagnes de dev créées avant le premier import du SRD.
    /// TODO : NOT NULL quand tous les environnements auront importé le SRD.
    /// </summary>
    public Guid? RulesetVersionId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public List<CampaignMember> Members { get; } = [];
}
