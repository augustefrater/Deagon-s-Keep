namespace DragonsKeep.Rules.Definitions;

/// <summary>
/// Espèce (table rules.species). En 5.2, elle ne donne pas de bonus de caractéristiques (c'est l'historique) :
/// une taille, une vitesse, des traits, et parfois une lignée à choisir.
/// </summary>
public sealed record SpeciesDefinition : RulesDefinition
{
    /// <summary>Une seule taille, ou un choix (l'humain est Moyen ou Petit).</summary>
    public required IReadOnlyList<CreatureSize> Sizes { get; init; }

    /// <summary>Vitesse de marche, en pieds.</summary>
    public required int Speed { get; init; }

    public IReadOnlyList<FeatureDefinition> Traits { get; init; } = [];

    /// <summary>Choix des traits : Sens aiguisés de l'elfe, compétence et don d'origine de l'humain, lignée…</summary>
    public IReadOnlyList<ChoiceDefinition> Choices { get; init; } = [];

    /// <summary>Lignée, ascendance ou héritage à choisir (elfe, gnome, tieffelin, drakéide, goliath). Vide sinon.</summary>
    public IReadOnlyList<LineageDefinition> Lineages { get; init; } = [];

    /// <summary>Sorts accordés par l'espèce quelle que soit la lignée (Présence d'outre-monde du tieffelin : Thaumaturgie).</summary>
    public IReadOnlyList<GrantedSpell> Spells { get; init; } = [];
}

/// <summary>Une lignée d'espèce : ses traits et les sorts accordés aux niveaux de personnage 1, 3 et 5.</summary>
public sealed record LineageDefinition
{
    public required string Slug { get; init; }

    public required string Name { get; init; }

    public IReadOnlyList<FeatureDefinition> Traits { get; init; } = [];

    public IReadOnlyList<GrantedSpell> Spells { get; init; } = [];
}

public enum CreatureSize
{
    Small,
    Medium,
}
