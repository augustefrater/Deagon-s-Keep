namespace DragonsKeep.Infrastructure.Rules;

/// <summary>
/// Une version importée du contenu de règles (table rules.ruleset_versions) : un snapshot de data/srd/
/// et ses compléments de data/effects/. Jamais modifiée : un contenu changé donne une nouvelle version,
/// et les personnages restent liés à celle avec laquelle ils ont été créés.
/// La version courante est la dernière importée (<see cref="ImportedAt"/> le plus récent).
/// </summary>
public sealed class RulesetVersion
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>Document source, par exemple « srd-5.2.1 ».</summary>
    public required string Source { get; init; }

    /// <summary>Nom du dossier de data/srd/ importé.</summary>
    public required string Snapshot { get; init; }

    /// <summary>SHA-256 du snapshot et des compléments : réimporter le même contenu ne crée pas de version.</summary>
    public required string Checksum { get; init; }

    /// <summary>Mention CC BY 4.0 exacte, affichée par le front.</summary>
    public required string Attribution { get; init; }

    public DateTimeOffset ImportedAt { get; init; }
}
