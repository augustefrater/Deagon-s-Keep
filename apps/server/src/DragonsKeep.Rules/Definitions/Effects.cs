using System.Text.Json.Serialization;

namespace DragonsKeep.Rules.Definitions;

/// <summary>
/// Effet d'une capacité, d'un trait ou d'un don, appliqué par le moteur sans code propre à chaque capacité.
/// Seuls les types dont les personnages ont besoin existent (attaque, dégâts, soins viendront avec le combat).
/// Le moteur les traite par un switch exhaustif : ajouter un type ici oblige à le traiter là.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(ModifierEffect), "modifier")]
[JsonDerivedType(typeof(ProficiencyEffect), "proficiency")]
[JsonDerivedType(typeof(UnarmoredArmorClassEffect), "unarmoredArmorClass")]
public abstract record EffectDefinition;

/// <summary>
/// Bonus ajouté à une valeur de la fiche : Value, plus le bonus de maîtrise si AddProficiencyBonus
/// (don Vigilant : initiative + bonus de maîtrise).
/// </summary>
public sealed record ModifierEffect : EffectDefinition
{
    public required ModifierTarget Target { get; init; }

    public int Value { get; init; }

    public bool AddProficiencyBonus { get; init; }

    /// <summary>Seule condition connue du moteur : en armure ou non (style de combat Défense : +1 CA en armure).</summary>
    public ModifierCondition? When { get; init; }

    /// <summary>Plafond d'une caractéristique augmentée (Champion primitif du barbare : jusqu'à 25).</summary>
    public int? Maximum { get; init; }
}

/// <summary>Maîtrise d'une compétence, d'un jet de sauvegarde, d'une armure, d'une arme, d'un outil ou d'une langue.</summary>
public sealed record ProficiencyEffect : EffectDefinition
{
    public required ProficiencyKind Kind { get; init; }

    /// <summary>Slug de l'élément maîtrisé : « perception », « light » (armures légères), « martial » (armes de guerre)…</summary>
    public required string Slug { get; init; }
}

/// <summary>
/// CA sans armure : Base + les modificateurs des caractéristiques listées.
/// Défense sans armure du barbare (Dex + Con, bouclier permis) et du moine (Dex + Sag, sans bouclier),
/// Résilience draconique de l'ensorceleur (Dex + Cha).
/// </summary>
public sealed record UnarmoredArmorClassEffect : EffectDefinition
{
    public required int Base { get; init; }

    public required IReadOnlyList<Ability> Abilities { get; init; }

    public required bool ShieldAllowed { get; init; }
}

public enum ModifierTarget
{
    ArmorClass,
    Speed,
    Initiative,
    HitPointsPerLevel,
    [JsonStringEnumMemberName("str")] Strength,
    [JsonStringEnumMemberName("dex")] Dexterity,
    [JsonStringEnumMemberName("con")] Constitution,
    [JsonStringEnumMemberName("int")] Intelligence,
    [JsonStringEnumMemberName("wis")] Wisdom,
    [JsonStringEnumMemberName("cha")] Charisma,
}

public enum ModifierCondition
{
    Armored,
    Unarmored,
}

public enum ProficiencyKind
{
    Skill,
    SavingThrow,
    Armor,
    Weapon,
    Tool,
    Language,
}
