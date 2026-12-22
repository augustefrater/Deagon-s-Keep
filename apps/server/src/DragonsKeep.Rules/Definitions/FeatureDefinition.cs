namespace DragonsKeep.Rules.Definitions;

/// <summary>
/// Capacité affichée sur la fiche (trait d'espèce, aptitude de classe, bénéfice de don).
/// Sans effet connu du moteur, elle est seulement affichée (features[].applied = false).
/// </summary>
public sealed record FeatureDefinition
{
    public required string Slug { get; init; }

    public required string Name { get; init; }

    /// <summary>Texte du SRD, en Markdown.</summary>
    public required string Description { get; init; }

    public IReadOnlyList<EffectDefinition> Effects { get; init; } = [];

    /// <summary>
    /// Sorts toujours préparés grâce à cette capacité : sorts de lignée, de domaine, de serment, Druidique
    /// (Communication avec les animaux)… Ils ne comptent pas dans les sorts préparés de la classe.
    /// </summary>
    public IReadOnlyList<GrantedSpell> Spells { get; init; } = [];
}

/// <summary>Sort accordé à partir d'un niveau de personnage (trait d'espèce) ou de classe (aptitude de classe), toujours préparé.</summary>
public sealed record GrantedSpell
{
    public required int Level { get; init; }

    public required string Spell { get; init; }
}
