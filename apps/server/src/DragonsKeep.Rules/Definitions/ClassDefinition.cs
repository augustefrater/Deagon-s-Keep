namespace DragonsKeep.Rules.Definitions;

/// <summary>Classe (table rules.classes), avec sa table de progression et sa sous-classe du SRD.</summary>
public sealed record ClassDefinition : RulesDefinition
{
    /// <summary>Faces du dé de points de vie : 6, 8, 10 ou 12.</summary>
    public required int HitDie { get; init; }

    public required IReadOnlyList<Ability> SavingThrows { get; init; }

    /// <summary>Maîtrises données sans choix (armures, armes). Les compétences et outils au choix sont dans les choix du niveau 1.</summary>
    public IReadOnlyList<ProficiencyEffect> Proficiencies { get; init; } = [];

    /// <summary>Absent pour une classe sans incantation (barbare, guerrier, moine, roublard).</summary>
    public SpellcastingDefinition? Spellcasting { get; init; }

    /// <summary>Les niveaux 1 à 20, dans l'ordre.</summary>
    public required IReadOnlyList<ClassLevelDefinition> Levels { get; init; }

    /// <summary>Sous-classes, choisies au niveau 3 (un choix de type <see cref="ChoiceKind.Subclass"/>).</summary>
    public IReadOnlyList<SubclassDefinition> Subclasses { get; init; } = [];
}

/// <summary>Une ligne de la table de classe : ce que le niveau apporte et ce qu'il demande de choisir.</summary>
public sealed record ClassLevelDefinition
{
    public required int Level { get; init; }

    /// <summary>Sorts mineurs connus à ce niveau (colonne « Cantrips »). Absent : pas de sorts mineurs.</summary>
    public int? Cantrips { get; init; }

    /// <summary>Sorts préparés à ce niveau (colonne « Prepared Spells »).</summary>
    public int? PreparedSpells { get; init; }

    /// <summary>Emplacements par niveau de sort : index 0 = niveau 1. Magie de pacte : [0, 0, 2] = deux emplacements de niveau 3.</summary>
    public IReadOnlyList<int> SpellSlots { get; init; } = [];

    /// <summary>Nombre de maîtrises d'armes (colonne « Weapon Mastery », ou 2 pour le paladin, le rôdeur et le roublard).</summary>
    public int? WeaponMasteries { get; init; }

    /// <summary>Autres colonnes de la table, pour l'affichage seulement : « Rages » → « 3 », « Sneak Attack » → « 2d6 ».</summary>
    public IReadOnlyDictionary<string, string> Columns { get; init; } = new Dictionary<string, string>();

    public IReadOnlyList<FeatureDefinition> Features { get; init; } = [];

    /// <summary>Choix demandés à ce niveau : compétences au niveau 1, sous-classe au 3, don au 4…</summary>
    public IReadOnlyList<ChoiceDefinition> Choices { get; init; } = [];
}

public sealed record SubclassDefinition
{
    public required string Slug { get; init; }

    public required string Name { get; init; }

    public required string Description { get; init; }

    /// <summary>Niveaux de classe auxquels la sous-classe apporte quelque chose. Ses sorts sont portés par ses aptitudes.</summary>
    public IReadOnlyList<SubclassLevelDefinition> Levels { get; init; } = [];
}

public sealed record SubclassLevelDefinition
{
    public required int Level { get; init; }

    public IReadOnlyList<FeatureDefinition> Features { get; init; } = [];

    public IReadOnlyList<ChoiceDefinition> Choices { get; init; } = [];
}

/// <summary>Incantation d'une classe, avec sa règle de changement des sorts préparés (section « Spellcasting » du SRD).</summary>
public sealed record SpellcastingDefinition
{
    public required Ability Ability { get; init; }

    /// <summary>Quand la liste peut changer : après un repos long (clerc, druide, magicien, paladin, rôdeur) ou à la montée de niveau.</summary>
    public required SpellPreparationChange ChangeOn { get; init; }

    /// <summary>Ce qui peut changer : toute la liste (clerc, druide, magicien) ou un seul sort.</summary>
    public required SpellPreparationScope ChangeScope { get; init; }

    /// <summary>Le magicien prépare ses sorts depuis son grimoire, pas depuis la liste de sa classe.</summary>
    public bool UsesSpellbook { get; init; }

    /// <summary>Repos qui rend les emplacements : long, ou court pour la magie de pacte de l'occultiste.</summary>
    public required RestKind SlotRecovery { get; init; }
}

public enum SpellPreparationChange
{
    LongRest,
    LevelUp,
}

public enum SpellPreparationScope
{
    WholeList,
    OneSpell,
}

public enum RestKind
{
    ShortRest,
    LongRest,
}
