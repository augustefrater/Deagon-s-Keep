using System.Text.Json.Serialization;

namespace DragonsKeep.SrdImport.Source;

// Champs des fixtures Open5e lus par l'importeur, un type par modèle. Noms en PascalCase, lus en snake_case.

internal abstract class SourceFields;

/// <summary>Enregistrement de premier niveau : il porte son document (« srd-2024 »).</summary>
internal abstract class DocumentFields : SourceFields
{
    public required string Document { get; init; }
}

/// <summary>Enregistrement enfant (trait d'espèce, bénéfice d'historique) : il porte la clé de son parent.</summary>
internal abstract class ChildFields : SourceFields
{
    public required string Parent { get; init; }
}

/// <summary>Spell.json.</summary>
internal sealed class SpellFields : DocumentFields
{
    public required string Name { get; init; }

    public required string Desc { get; init; }

    public required int Level { get; init; }

    public required string School { get; init; }

    public string? HigherLevel { get; init; }

    public required string RangeText { get; init; }

    public required bool Ritual { get; init; }

    /// <summary>« action », « bonus-action », « reaction », « 1minute »…</summary>
    public required string CastingTime { get; init; }

    /// <summary>Déclencheur d'un sort de réaction : « which you take when… ».</summary>
    public string? ReactionCondition { get; init; }

    public required bool Verbal { get; init; }

    public required bool Somatic { get; init; }

    public required bool Material { get; init; }

    public string? MaterialSpecified { get; init; }

    public required string Duration { get; init; }

    public required bool Concentration { get; init; }

    /// <summary>Clés des classes : « srd-2024_bard ».</summary>
    public required List<string> Classes { get; init; }
}

/// <summary>Item.json (objets non magiques). Armor et Weapon renvoient vers Armor.json et Weapon.json.</summary>
internal sealed class ItemFields : DocumentFields
{
    public required string Name { get; init; }

    public required string Desc { get; init; }

    public required string Category { get; init; }

    // Décimaux écrits en texte dans la source (« 25.00 »).
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public required decimal Cost { get; init; }

    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public required decimal Weight { get; init; }

    public string? Armor { get; init; }

    public string? Weapon { get; init; }
}

/// <summary>Armor.json. Le bouclier en fait partie (CA de base 2).</summary>
internal sealed class ArmorFields : DocumentFields
{
    public required int AcBase { get; init; }

    public required bool AcAddDexmod { get; init; }

    public int? AcCapDexmod { get; init; }

    public int? StrengthScoreRequired { get; init; }

    public required bool GrantsStealthDisadvantage { get; init; }
}

/// <summary>Weapon.json. Range et LongRange valent 0 pour une arme de corps à corps sans lancer.</summary>
internal sealed class WeaponFields : DocumentFields
{
    public required string DamageDice { get; init; }

    public required string DamageType { get; init; }

    public required bool IsSimple { get; init; }

    public required int Range { get; init; }

    public required int LongRange { get; init; }
}

/// <summary>WeaponProperty.json. Type vaut « Mastery » pour une maîtrise d'arme (5.2), null sinon.</summary>
internal sealed class WeaponPropertyFields : DocumentFields
{
    public string? Type { get; init; }
}

/// <summary>WeaponPropertyAssignment.json : une propriété d'une arme, avec un détail (« 1d10 » pour Versatile).</summary>
internal sealed class WeaponPropertyAssignmentFields : DocumentFields
{
    public required string Weapon { get; init; }

    public required string Property { get; init; }

    public string? Detail { get; init; }
}

/// <summary>ConditionDescription.json et SkillDescription.json : un slug décrit et son texte.</summary>
internal sealed class DescriptionFields : DocumentFields
{
    public required string Desc { get; init; }
}

/// <summary>Species.json et Background.json : seul le nom est utilisé (desc est vide dans la source).</summary>
internal sealed class NamedFields : DocumentFields
{
    public required string Name { get; init; }
}

/// <summary>SpeciesTrait.json. Type vaut « SIZE » ou « SPEED » pour la taille et la vitesse, null pour un trait.</summary>
internal sealed class SpeciesTraitFields : ChildFields
{
    public required string Name { get; init; }

    public required string Desc { get; init; }

    public string? Type { get; init; }

    public required int Order { get; init; }
}

/// <summary>BackgroundBenefit.json : une ligne de l'historique (« Ability Scores », « Feat »…), en texte.</summary>
internal sealed class BackgroundBenefitFields : ChildFields
{
    public required string Name { get; init; }

    public required string Desc { get; init; }
}
