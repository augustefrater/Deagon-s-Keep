namespace DragonsKeep.Rules.Definitions;

/// <summary>Don (table rules.feats).</summary>
public sealed record FeatDefinition : RulesDefinition
{
    /// <summary>Copiée dans la colonne category : l'assistant filtre dessus.</summary>
    public required FeatCategory Category { get; init; }

    public FeatPrerequisite? Prerequisite { get; init; }

    /// <summary>Pris plusieurs fois (Initié à la magie : une liste de sorts différente à chaque fois).</summary>
    public bool Repeatable { get; init; }

    /// <summary>
    /// Clé du choix qui doit changer à chaque prise d'un don répétable : spellList pour Initié à la magie
    /// (« une liste de sorts différente à chaque fois »). Absent : le don se reprend avec les mêmes choix.
    /// </summary>
    public string? RepeatChoiceKey { get; init; }

    /// <summary>Choix du don : augmentation de caractéristiques, liste et sorts d'Initié à la magie…</summary>
    public IReadOnlyList<ChoiceDefinition> Choices { get; init; } = [];

    /// <summary>Bénéfices du don, avec leurs effets quand le moteur sait les appliquer.</summary>
    public IReadOnlyList<FeatureDefinition> Benefits { get; init; } = [];
}

/// <summary>
/// Prérequis d'un don : un niveau minimal, une caractéristique au moins égale à AbilityMinimum parmi Abilities,
/// et une aptitude (style de combat, incantation). Toutes les conditions présentes doivent être remplies.
/// </summary>
public sealed record FeatPrerequisite
{
    public int? MinimumLevel { get; init; }

    /// <summary>Il suffit d'une caractéristique de la liste (Lutteur : Force ou Dextérité à 13).</summary>
    public IReadOnlyList<Ability> Abilities { get; init; } = [];

    public int? AbilityMinimum { get; init; }

    /// <summary>« Spellcasting Feature » : une classe qui lance des sorts (Don du rappel de sort).</summary>
    public bool RequiresSpellcasting { get; init; }

    /// <summary>« Fighting Style Feature » : les dons de style de combat, pris avec l'aptitude Style de combat.</summary>
    public bool RequiresFightingStyle { get; init; }
}

public enum FeatCategory
{
    Origin,
    General,
    FightingStyle,
    EpicBoon,
}
