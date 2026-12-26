using DragonsKeep.Rules.Definitions;

namespace DragonsKeep.Rules.Characters;

/// <summary>
/// La fiche calculée par le moteur, jamais stockée : recalculée à chaque lecture depuis le build et l'état.
/// L'incantation (sources, DD, emplacements) s'ajoute à la fonctionnalité suivante.
/// </summary>
public sealed record CharacterSheet
{
    public required int Level { get; init; }

    public required int ProficiencyBonus { get; init; }

    /// <summary>Clés « str », « dex »… comme dans le build.</summary>
    public required IReadOnlyDictionary<Ability, AbilitySheet> Abilities { get; init; }

    /// <summary>Les 18 compétences, maîtrisées ou non, par slug.</summary>
    public required IReadOnlyList<SkillSheet> Skills { get; init; }

    /// <summary>10 + le bonus de Perception.</summary>
    public required int PassivePerception { get; init; }

    public required int ArmorClass { get; init; }

    public required int Initiative { get; init; }

    /// <summary>Vitesse de marche, en pieds.</summary>
    public required int Speed { get; init; }

    /// <summary>Null tant que la taille n'est pas choisie (humain : Moyen ou Petit).</summary>
    public CreatureSize? Size { get; init; }

    public required HitPointsSheet HitPoints { get; init; }

    public required HitPointDiceSheet HitPointDice { get; init; }

    public required ProficienciesSheet Proficiencies { get; init; }

    public required IReadOnlyList<string> WeaponMasteries { get; init; }

    public required IReadOnlyList<FeatSheet> Feats { get; init; }

    public required IReadOnlyList<FeatureSheet> Features { get; init; }

    /// <summary>Les états en cours, depuis l'état de jeu. Null pour un brouillon (pas encore d'état).</summary>
    public IReadOnlyList<string>? Conditions { get; init; }
}

public sealed record AbilitySheet(int Score, int Modifier, int SavingThrow, bool Proficient);

/// <summary>Expertise : le bonus de maîtrise compte double.</summary>
public sealed record SkillSheet(string Slug, int Bonus, bool Proficient, bool Expertise);

/// <summary>Current et Temporary viennent de l'état : null pour un brouillon.</summary>
public sealed record HitPointsSheet(int Max, int? Current, int? Temporary);

/// <summary>Die : faces du dé (10 pour un d10). Total : un dé par niveau. Used : depuis l'état.</summary>
public sealed record HitPointDiceSheet(int Die, int Total, int? Used);

public sealed record ProficienciesSheet(
    IReadOnlyList<string> Armor,
    IReadOnlyList<string> Weapons,
    IReadOnlyList<string> Tools,
    IReadOnlyList<string> Languages);

/// <summary>Source : ce qui a donné le don (« human », « acolyte », « fighter »…).</summary>
public sealed record FeatSheet(string Slug, string Name, string Source);

/// <summary>Applied : le moteur applique ses effets ; sinon la capacité est seulement affichée (son texte).</summary>
public sealed record FeatureSheet(string Slug, string Name, string Source, bool Applied);
