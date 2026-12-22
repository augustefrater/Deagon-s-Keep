namespace DragonsKeep.Rules.Definitions;

/// <summary>Objet (table rules.items). Category est aussi une colonne, pour le filtre de l'assistant.</summary>
public sealed record ItemDefinition : RulesDefinition
{
    /// <summary>Catégorie de la source : « weapon », « armor », « tools », « adventuring-gear »…</summary>
    public required string Category { get; init; }

    /// <summary>Prix en pièces d'or.</summary>
    public required decimal CostInGold { get; init; }

    /// <summary>Poids en livres.</summary>
    public required decimal Weight { get; init; }

    public required string Description { get; init; }

    /// <summary>Présent pour une armure ou un bouclier : c'est ce que le moteur lit pour la CA.</summary>
    public ArmorProperties? Armor { get; init; }

    /// <summary>Présent pour une arme : affiché, et nécessaire aux maîtrises d'armes.</summary>
    public WeaponProperties? Weapon { get; init; }
}

public sealed record ArmorProperties
{
    public required ArmorCategory Category { get; init; }

    /// <summary>CA de base (armure), ou bonus (bouclier : 2).</summary>
    public required int ArmorClass { get; init; }

    /// <summary>Le modificateur de Dextérité s'ajoute (armures légères et intermédiaires).</summary>
    public required bool AddDexterity { get; init; }

    /// <summary>Plafond du modificateur de Dextérité (2 pour les armures intermédiaires). Absent : pas de plafond.</summary>
    public int? DexterityCap { get; init; }

    public int? StrengthRequired { get; init; }

    public required bool StealthDisadvantage { get; init; }
}

public sealed record WeaponProperties
{
    /// <summary>Arme courante (simple) ou de guerre (martial).</summary>
    public required bool Martial { get; init; }

    /// <summary>« 1d8 ».</summary>
    public required string Damage { get; init; }

    public required string DamageType { get; init; }

    /// <summary>Propriétés : « finesse », « light », « versatile »…</summary>
    public IReadOnlyList<string> Properties { get; init; } = [];

    /// <summary>Portée normale et longue en pieds, pour une arme à distance ou de lancer (« 150/600 »).</summary>
    public int? NormalRange { get; init; }

    public int? LongRange { get; init; }

    /// <summary>Dégâts à deux mains d'une arme polyvalente (« 1d10 »).</summary>
    public string? VersatileDamage { get; init; }

    /// <summary>Propriété de maîtrise d'arme (5.2) : « topple », « vex »…</summary>
    public string? Mastery { get; init; }
}

public enum ArmorCategory
{
    Light,
    Medium,
    Heavy,
    Shield,
}
