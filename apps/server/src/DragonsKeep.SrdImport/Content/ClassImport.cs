using System.Globalization;
using System.Text.RegularExpressions;
using DragonsKeep.Infrastructure.Rules;
using DragonsKeep.Rules.Definitions;
using DragonsKeep.SrdImport.Source;

namespace DragonsKeep.SrdImport.Content;

/// <summary>
/// Classes et sous-classes. Depuis la source : dé de vie, jets de sauvegarde, type d'incantation, colonnes de la
/// table (sorts mineurs, sorts préparés, emplacements, maîtrises d'armes…), aptitudes et leurs niveaux.
/// Depuis data/effects/classes.json : maîtrises, règle d'incantation, choix par niveau, effets et sorts des aptitudes.
/// </summary>
internal static partial class ClassImport
{
    private const int MaxLevel = 20;

    // Colonnes lues par le moteur ; les autres colonnes de la table vont dans Columns, pour l'affichage.
    private const string CantripsColumn = "Cantrips";
    private const string PreparedSpellsColumn = "Prepared Spells";
    private const string WeaponMasteryColumn = "Weapon Mastery";
    private const string PactSlotsColumn = "Spell Slots";
    private const string PactSlotLevelColumn = "Slot Level";

    public static List<ClassEntry> Read(SnapshotReader snapshot, string effectsDirectory, Guid rulesetVersionId)
    {
        var records = snapshot.Read<CharacterClassFields>("CharacterClass.json");
        var classes = records.Where(r => r.Fields.SubclassOf is null).ToList();
        var subclasses = records.Where(r => r.Fields.SubclassOf is not null).ToLookup(r => r.Fields.SubclassOf!);
        var orphan = subclasses.FirstOrDefault(group => classes.All(c => c.Pk != group.Key));
        if (orphan is not null)
        {
            throw new InvalidDataException($"CharacterClass.json : sous-classe d'une classe inconnue « {orphan.Key} ».");
        }

        var features = snapshot.ReadChildren<ClassFeatureFields>("ClassFeature.json", records.Select(r => r.Pk));
        var items = snapshot.ReadChildren<ClassFeatureItemFields>(
            "ClassFeatureItem.json", features.SelectMany(group => group).Select(f => f.Pk));
        var complements = Complements.Read<ClassComplement>(
            effectsDirectory, "classes.json", classes.Select(c => SnapshotReader.Slug(c.Pk)));

        return [.. classes.Select(c =>
        {
            var definition = ToDefinition(c, complements[SnapshotReader.Slug(c.Pk)], subclasses[c.Pk], features, items);
            return new ClassEntry { RulesetVersionId = rulesetVersionId, Slug = definition.Slug, Name = definition.Name, Data = definition };
        })];
    }

    private static ClassDefinition ToDefinition(
        SourceRecord<CharacterClassFields> source,
        ClassComplement complement,
        IEnumerable<SourceRecord<CharacterClassFields>> sourceSubclasses,
        ILookup<string, SourceRecord<ClassFeatureFields>> features,
        ILookup<string, SourceRecord<ClassFeatureItemFields>> items)
    {
        var slug = SnapshotReader.Slug(source.Pk);
        var context = $"classes.json, {slug}";
        var classFeatures = features[source.Pk].ToList();

        // Le type d'incantation de la source et la règle d'incantation du complément doivent concorder.
        if ((source.Fields.CasterType == "NONE") != (complement.Spellcasting is null))
        {
            throw new InvalidDataException(
                $"{context} : incantation « {source.Fields.CasterType} » dans la source, règle d'incantation "
                + (complement.Spellcasting is null ? "absente" : "présente") + " dans le complément.");
        }

        var table = new ClassTable(classFeatures, items, context);
        var levelFeatures = FeaturesByLevel(context, classFeatures, items, complement);

        var levels = Enumerable.Range(1, MaxLevel).Select(level => new ClassLevelDefinition
        {
            Level = level,
            Cantrips = table.Int(CantripsColumn, level),
            PreparedSpells = table.Int(PreparedSpellsColumn, level),
            SpellSlots = table.SpellSlots(level),
            // Le paladin, le rôdeur et le roublard ont toujours 2 maîtrises : leur table n'a pas de colonne.
            WeaponMasteries = table.Int(WeaponMasteryColumn, level) ?? complement.WeaponMasteries,
            Columns = table.DisplayColumns(level),
            Features = levelFeatures.GetValueOrDefault(level, []),
            Choices = complement.Levels.GetValueOrDefault(level)?.Choices ?? [],
        }).ToList();

        var subclassComplements = Complements.Match(
            $"{context}, subclasses", complement.Subclasses, sourceSubclasses.Select(s => SnapshotReader.Slug(s.Pk)));

        return new ClassDefinition
        {
            Slug = slug,
            Name = source.Fields.Name,
            HitDie = ParseHitDie(source.Fields.HitDice, context),
            SavingThrows = SavingThrows(source.Fields.SavingThrows, complement.SavingThrows, context),
            Proficiencies = complement.Proficiencies,
            Spellcasting = complement.Spellcasting,
            Levels = levels,
            Subclasses = [.. sourceSubclasses.Select(s => ToSubclass(s, subclassComplements[SnapshotReader.Slug(s.Pk)], features, items))],
        };
    }

    private static SubclassDefinition ToSubclass(
        SourceRecord<CharacterClassFields> source,
        FeaturesComplement complement,
        ILookup<string, SourceRecord<ClassFeatureFields>> features,
        ILookup<string, SourceRecord<ClassFeatureItemFields>> items)
    {
        var slug = SnapshotReader.Slug(source.Pk);
        var levelFeatures = FeaturesByLevel($"classes.json, {slug}", [.. features[source.Pk]], items, complement);

        return new SubclassDefinition
        {
            Slug = slug,
            Name = source.Fields.Name,
            Description = source.Fields.Desc
                ?? throw new InvalidDataException($"CharacterClass.json : la sous-classe {slug} n'a pas de description."),
            // Seuls les niveaux où la sous-classe apporte une aptitude ou un choix.
            Levels = [.. levelFeatures.Keys.Union(complement.Levels.Keys).Order().Select(level => new SubclassLevelDefinition
            {
                Level = level,
                Features = levelFeatures.GetValueOrDefault(level, []),
                Choices = complement.Levels.GetValueOrDefault(level)?.Choices ?? [],
            })],
        };
    }

    /// <summary>
    /// Les aptitudes (FeatureType null) et les listes d'options, rangées par niveau gagné. Une aptitude sans niveau
    /// dans la source doit en recevoir un du complément (FeatureLevels) ou être explicitement ignorée
    /// (IgnoredFeatures : les listes de sorts, déjà données par Spell.json).
    /// </summary>
    private static Dictionary<int, List<FeatureDefinition>> FeaturesByLevel(
        string context,
        List<SourceRecord<ClassFeatureFields>> sourceFeatures,
        ILookup<string, SourceRecord<ClassFeatureItemFields>> items,
        FeaturesComplement complement)
    {
        var candidates = sourceFeatures
            .Where(f => f.Fields.FeatureType is null or "CLASS_FEATURE_OPTION_LIST")
            .ToDictionary(f => SnapshotReader.ChildSlug(f.Pk));

        RequireKnown(context, "features", complement.Features.Keys, candidates.Keys);
        RequireKnown(context, "featureLevels", complement.FeatureLevels.Keys, candidates.Keys);
        RequireKnown(context, "ignoredFeatures", complement.IgnoredFeatures, candidates.Keys);
        var badLevel = complement.Levels.Keys.FirstOrDefault(level => level is < 1 or > MaxLevel);
        if (badLevel != 0)
        {
            throw new InvalidDataException($"{context} : niveau {badLevel} hors de 1..{MaxLevel}.");
        }

        var byLevel = new Dictionary<int, List<FeatureDefinition>>();
        foreach (var (slug, source) in candidates)
        {
            if (complement.IgnoredFeatures.Contains(slug))
            {
                continue;
            }

            // Le complément corrige les niveaux de la source quand elle se trompe (Expertise du barde : 2 et 9).
            var levels = complement.FeatureLevels.GetValueOrDefault(slug)
                ?? [.. items[source.Pk].Select(i => i.Fields.Level).Distinct().Order()];
            if (levels.Count == 0)
            {
                throw new InvalidDataException($"{context} : l'aptitude {slug} n'a pas de niveau (featureLevels ou ignoredFeatures).");
            }

            var featureComplement = complement.Features.GetValueOrDefault(slug) ?? new FeatureComplement();
            // Une aptitude listée à plusieurs niveaux (Amélioration de caractéristique) ne doit pas appliquer ses effets plusieurs fois.
            if (levels.Count > 1 && (featureComplement.Effects.Count > 0 || featureComplement.Spells.Count > 0))
            {
                throw new InvalidDataException($"{context} : l'aptitude {slug}, gagnée à plusieurs niveaux, ne peut pas porter d'effets.");
            }

            var feature = new FeatureDefinition
            {
                Slug = slug,
                Name = source.Fields.Name,
                Description = source.Fields.Desc,
                Effects = featureComplement.Effects,
                Spells = featureComplement.Spells,
            };
            foreach (var level in levels)
            {
                byLevel.TryAdd(level, []);
                byLevel[level].Add(feature);
            }
        }

        return byLevel;
    }

    private static void RequireKnown(string context, string what, IEnumerable<string> slugs, IEnumerable<string> known)
    {
        var unknown = slugs.Except(known).ToList();
        if (unknown.Count > 0)
        {
            throw new InvalidDataException($"{context}, {what} : aptitudes absentes de la source : {string.Join(", ", unknown)}.");
        }
    }

    /// <summary>« D8 » → 8.</summary>
    /// <summary>
    /// Les jets de sauvegarde de la source, sauf correction du complément. Open5e se trompe pour le guerrier
    /// (« dex, str ») et le moine (« dex, wis ») : le PDF 5.2.1 dit Force et Constitution, Force et Dextérité.
    /// Une correction devenue identique à la source fait échouer l'import : elle n'a plus lieu d'être.
    /// </summary>
    private static List<Ability> SavingThrows(IReadOnlyList<string> source, IReadOnlyList<Ability>? correction, string context)
    {
        var fromSource = source.Select(AbilityCodes.Parse).ToList();
        if (correction is null)
        {
            return fromSource;
        }

        return correction.Order().SequenceEqual(fromSource.Order())
            ? throw new InvalidDataException($"{context} : la correction savingThrows est identique à la source, retire-la du complément.")
            : [.. correction];
    }

    private static int ParseHitDie(string? text, string context)
    {
        var match = HitDiePattern().Match(text ?? "");
        return match.Success
            ? int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture)
            : throw new InvalidDataException($"{context} : dé de vie illisible « {text} ».");
    }

    [GeneratedRegex(@"^D(\d+)$")]
    private static partial Regex HitDiePattern();

    /// <summary>
    /// Les colonnes de la table de classe : une « aptitude » de type CLASS_TABLE_DATA ou SPELL_SLOTS par colonne,
    /// et un ClassFeatureItem par niveau avec sa valeur.
    /// </summary>
    private sealed partial class ClassTable
    {
        private readonly string _context;
        private readonly Dictionary<string, Dictionary<int, string>> _columns = [];

        // Emplacements par niveau de sort : index 0 = niveau 1 (colonnes « 1st » à « 9th »).
        private readonly Dictionary<int, Dictionary<int, string>> _slots = [];

        public ClassTable(
            List<SourceRecord<ClassFeatureFields>> features,
            ILookup<string, SourceRecord<ClassFeatureItemFields>> items,
            string context)
        {
            _context = context;
            foreach (var feature in features)
            {
                if (feature.Fields.FeatureType == "CLASS_TABLE_DATA")
                {
                    _columns[feature.Fields.Name] = Values(feature, items);
                }
                else if (feature.Fields.FeatureType == "SPELL_SLOTS")
                {
                    _slots[ParseOrdinal(feature.Fields.Name)] = Values(feature, items);
                }
            }
        }

        public int? Int(string column, int level) =>
            _columns.TryGetValue(column, out var values) && values.TryGetValue(level, out var value)
                ? ParseInt(value)
                : null;

        public IReadOnlyList<int> SpellSlots(int level)
        {
            // Magie de pacte (occultiste) : un nombre d'emplacements, tous du même niveau.
            if (_columns.ContainsKey(PactSlotsColumn))
            {
                var count = Int(PactSlotsColumn, level) ?? 0;
                var slotLevel = ParseOrdinal(_columns[PactSlotLevelColumn][level]);
                return [.. Enumerable.Repeat(0, slotLevel - 1), count];
            }

            var slots = Enumerable.Range(1, 9)
                .Select(spellLevel => _slots.TryGetValue(spellLevel, out var values) && values.TryGetValue(level, out var value) ? ParseInt(value) : 0)
                .ToList();
            // Sans les zéros de fin : un barde de niveau 1 a [2], pas [2, 0, 0, 0, 0, 0, 0, 0, 0].
            var last = slots.FindLastIndex(count => count > 0);
            return slots[..(last + 1)];
        }

        public Dictionary<string, string> DisplayColumns(int level) =>
            _columns
                .Where(c => c.Key is not (CantripsColumn or PreparedSpellsColumn or WeaponMasteryColumn or PactSlotsColumn or PactSlotLevelColumn))
                .Where(c => c.Value.ContainsKey(level))
                .ToDictionary(c => c.Key, c => c.Value[level]);

        private Dictionary<int, string> Values(
            SourceRecord<ClassFeatureFields> feature,
            ILookup<string, SourceRecord<ClassFeatureItemFields>> items)
        {
            var values = new Dictionary<int, string>();
            foreach (var item in items[feature.Pk])
            {
                var value = item.Fields.ColumnValue
                    ?? throw new InvalidDataException($"{_context} : colonne {feature.Fields.Name} sans valeur au niveau {item.Fields.Level}.");
                // La source répète parfois un niveau (Weapon Mastery du guerrier au niveau 1) : accepté si la valeur est la même.
                if (values.TryGetValue(item.Fields.Level, out var existing) && existing != value)
                {
                    throw new InvalidDataException(
                        $"{_context} : colonne {feature.Fields.Name}, deux valeurs au niveau {item.Fields.Level} ({existing}, {value}).");
                }

                values[item.Fields.Level] = value;
            }

            return values;
        }

        private int ParseInt(string value) =>
            int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number)
                ? number
                : throw new InvalidDataException($"{_context} : nombre illisible « {value} ».");

        /// <summary>« 1st », « 2nd », « 3rd », « 9th » → 1, 2, 3, 9.</summary>
        private int ParseOrdinal(string value)
        {
            var match = OrdinalPattern().Match(value);
            return match.Success
                ? int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture)
                : throw new InvalidDataException($"{_context} : niveau d'emplacement illisible « {value} ».");
        }

        [GeneratedRegex(@"^([1-9])(st|nd|rd|th)$")]
        private static partial Regex OrdinalPattern();
    }

    /// <summary>Ce que le complément ajoute aux aptitudes d'une classe ou d'une sous-classe.</summary>
    private record FeaturesComplement
    {
        /// <summary>Effets et sorts accordés, par slug d'aptitude.</summary>
        public IReadOnlyDictionary<string, FeatureComplement> Features { get; init; } = new Dictionary<string, FeatureComplement>();

        /// <summary>Niveaux d'une aptitude, quand la source n'en donne pas ou se trompe.</summary>
        public IReadOnlyDictionary<string, IReadOnlyList<int>> FeatureLevels { get; init; } = new Dictionary<string, IReadOnlyList<int>>();

        /// <summary>Aptitudes de la source à ne pas importer (les listes de sorts, déjà données par Spell.json).</summary>
        public IReadOnlyList<string> IgnoredFeatures { get; init; } = [];

        /// <summary>Choix demandés, par niveau de classe.</summary>
        public IReadOnlyDictionary<int, LevelComplement> Levels { get; init; } = new Dictionary<int, LevelComplement>();
    }

    private sealed record ClassComplement : FeaturesComplement
    {
        /// <summary>Correction des jets de sauvegarde de la source, quand elle contredit le PDF 5.2.1.</summary>
        public IReadOnlyList<Ability>? SavingThrows { get; init; }

        /// <summary>Maîtrises d'armures, d'armes et d'outils données sans choix (texte « Core Traits » de la source).</summary>
        public IReadOnlyList<ProficiencyEffect> Proficiencies { get; init; } = [];

        public SpellcastingDefinition? Spellcasting { get; init; }

        /// <summary>Nombre de maîtrises d'armes d'une classe dont la table n'a pas de colonne « Weapon Mastery ».</summary>
        public int? WeaponMasteries { get; init; }

        public IReadOnlyDictionary<string, FeaturesComplement> Subclasses { get; init; } = new Dictionary<string, FeaturesComplement>();
    }

    private sealed record LevelComplement
    {
        public required IReadOnlyList<ChoiceDefinition> Choices { get; init; }
    }
}
