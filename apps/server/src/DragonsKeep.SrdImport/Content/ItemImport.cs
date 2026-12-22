using DragonsKeep.Infrastructure.Rules;
using DragonsKeep.Rules.Definitions;
using DragonsKeep.SrdImport.Source;

namespace DragonsKeep.SrdImport.Content;

/// <summary>
/// Objets non magiques : Item.json, complété par Armor.json et Weapon.json (et les propriétés d'armes)
/// pour les armures et les armes. Les objets magiques (MagicItem.json) sont hors périmètre.
/// </summary>
internal static class ItemImport
{
    public static List<ItemEntry> Read(SnapshotReader snapshot, Guid rulesetVersionId)
    {
        var armors = snapshot.Read<ArmorFields>("Armor.json")
            .ToDictionary(r => r.Pk, r => ToArmor(SnapshotReader.Slug(r.Pk), r.Fields));

        var properties = snapshot.Read<WeaponPropertyFields>("WeaponProperty.json")
            .ToDictionary(r => r.Pk, r => r.Fields);
        var assignments = snapshot.Read<WeaponPropertyAssignmentFields>("WeaponPropertyAssignment.json")
            .ToLookup(r => r.Fields.Weapon, r => r.Fields);
        var weapons = snapshot.Read<WeaponFields>("Weapon.json")
            .ToDictionary(r => r.Pk, r => ToWeapon(r.Fields, assignments[r.Pk], properties));

        return [.. snapshot.Read<ItemFields>("Item.json").Select(r =>
        {
            var slug = SnapshotReader.Slug(r.Pk);
            var item = new ItemDefinition
            {
                Slug = slug,
                Name = r.Fields.Name,
                Category = r.Fields.Category,
                CostInGold = r.Fields.Cost,
                Weight = r.Fields.Weight,
                Description = r.Fields.Desc,
                Armor = r.Fields.Armor is { } armor ? Find(armors, armor, slug) : null,
                Weapon = r.Fields.Weapon is { } weapon ? Find(weapons, weapon, slug) : null,
            };
            return new ItemEntry
            {
                RulesetVersionId = rulesetVersionId,
                Slug = slug,
                Name = item.Name,
                Data = item,
                Category = item.Category,
            };
        })];
    }

    private static ArmorProperties ToArmor(string slug, ArmorFields source) => new()
    {
        Category = ArmorCategoryOf(slug, source),
        ArmorClass = source.AcBase,
        AddDexterity = source.AcAddDexmod,
        DexterityCap = source.AcCapDexmod,
        StrengthRequired = source.StrengthScoreRequired,
        StealthDisadvantage = source.GrantsStealthDisadvantage,
    };

    // La source ne donne pas la catégorie d'armure : elle se déduit de la règle de Dextérité du SRD.
    // Lourde : pas de Dextérité. Intermédiaire : Dextérité plafonnée à 2. Légère : Dextérité entière.
    private static ArmorCategory ArmorCategoryOf(string slug, ArmorFields source) => (slug, source.AcAddDexmod, source.AcCapDexmod) switch
    {
        ("shield", _, _) => ArmorCategory.Shield,
        (_, false, _) => ArmorCategory.Heavy,
        (_, true, null) => ArmorCategory.Light,
        (_, true, _) => ArmorCategory.Medium,
    };

    private static WeaponProperties ToWeapon(
        WeaponFields source,
        IEnumerable<WeaponPropertyAssignmentFields> assignments,
        Dictionary<string, WeaponPropertyFields> properties)
    {
        var weaponProperties = new List<string>();
        string? mastery = null;
        string? versatileDamage = null;

        foreach (var assignment in assignments)
        {
            var property = Find(properties, assignment.Property, assignment.Weapon);
            // Slugs « srd-2024_finesse-wp » et « srd-2024_topple-mastery » : le suffixe dit le type.
            var isMastery = property.Type == "Mastery";
            var slug = WithoutSuffix(SnapshotReader.Slug(assignment.Property), isMastery ? "-mastery" : "-wp");

            if (!isMastery)
            {
                weaponProperties.Add(slug);
            }
            else if (mastery is null)
            {
                mastery = slug;
            }
            else
            {
                throw new InvalidDataException($"WeaponPropertyAssignment.json : {assignment.Weapon} a deux maîtrises.");
            }

            if (slug == "versatile")
            {
                versatileDamage = assignment.Detail;
            }
        }

        return new WeaponProperties
        {
            Martial = !source.IsSimple,
            Damage = source.DamageDice,
            DamageType = source.DamageType,
            Properties = weaponProperties,
            Mastery = mastery,
            NormalRange = source.Range > 0 ? source.Range : null,
            LongRange = source.LongRange > 0 ? source.LongRange : null,
            VersatileDamage = versatileDamage,
        };
    }

    private static string WithoutSuffix(string slug, string suffix) =>
        slug.EndsWith(suffix, StringComparison.Ordinal)
            ? slug[..^suffix.Length]
            : throw new InvalidDataException($"Propriété d'arme « {slug} » sans le suffixe « {suffix} ».");

    private static T Find<T>(Dictionary<string, T> values, string key, string referencedBy) =>
        values.TryGetValue(key, out var value)
            ? value
            : throw new InvalidDataException($"« {key} », utilisé par {referencedBy}, est absent du snapshot.");
}
