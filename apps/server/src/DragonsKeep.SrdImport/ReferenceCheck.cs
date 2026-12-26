using DragonsKeep.Infrastructure.Rules;
using DragonsKeep.Rules.Definitions;

namespace DragonsKeep.SrdImport;

/// <summary>
/// Vérifie que chaque slug cité par un complément existe dans le contenu importé : une compétence, un outil,
/// une langue, un sort ou un don mal orthographié ferait sinon échouer le moteur bien plus tard, chez un joueur.
/// </summary>
internal sealed class ReferenceCheck
{
    private static readonly HashSet<string> _abilities = [.. AbilityCodes.All];

    private static readonly HashSet<string> _armorCategories = ["light", "medium", "heavy", "shield"];

    private readonly HashSet<string> _skills;
    private readonly HashSet<string> _languages;
    private readonly HashSet<string> _spells;
    private readonly HashSet<string> _cantrips;
    private readonly HashSet<string> _tools;
    private readonly HashSet<string> _weapons;
    private readonly HashSet<string> _masteryWeapons;
    private readonly HashSet<string> _spellcastingClasses;
    private readonly HashSet<string> _skillsAndTools;
    private readonly Dictionary<string, FeatDefinition> _feats;
    private readonly HashSet<string> _featSlugs;

    public ReferenceCheck(
        IEnumerable<SkillEntry> skills,
        IEnumerable<LanguageEntry> languages,
        IEnumerable<SpellEntry> spells,
        IEnumerable<ItemEntry> items,
        IEnumerable<ClassEntry> classes,
        IEnumerable<FeatEntry> feats)
    {
        _skills = [.. skills.Select(s => s.Slug)];
        _languages = [.. languages.Select(l => l.Slug)];
        _spells = [.. spells.Select(s => s.Slug)];
        _cantrips = [.. spells.Where(s => s.Level == 0).Select(s => s.Slug)];
        _tools = [.. items.Where(i => i.Category == "tools").Select(i => i.Slug)];
        // Une maîtrise d'arme porte sur une catégorie (« simple », « martial ») ou sur une arme précise.
        _weapons = ["simple", "martial", .. items.Where(i => i.Data.Weapon is not null).Select(i => i.Slug)];
        _masteryWeapons = [.. items.Where(i => i.Data.Weapon?.Mastery is not null).Select(i => i.Slug)];
        // Initié à la magie choisit la liste d'une classe qui lance des sorts.
        _spellcastingClasses = [.. classes.Where(c => c.Data.Spellcasting is not null).Select(c => c.Slug)];
        // Le don Doué mélange compétences et outils dans un même choix.
        _skillsAndTools = [.. _skills, .. _tools];
        _feats = feats.ToDictionary(f => f.Slug, f => f.Data);
        _featSlugs = [.. _feats.Keys];
    }

    public void Check(SpeciesDefinition species)
    {
        var context = $"species.json, {species.Slug}";
        CheckFeatures(species.Traits, context);
        CheckChoices(species.Choices, context, [.. species.Lineages.Select(l => l.Slug)]);

        foreach (var lineage in species.Lineages)
        {
            CheckFeatures(lineage.Traits, $"{context}, {lineage.Slug}");
        }
    }

    public void Check(BackgroundDefinition background)
    {
        var context = $"backgrounds.json, {background.Slug}";
        CheckProficiencies(background.Proficiencies, context);
        CheckChoices(background.Choices, context);

        var grant = background.OriginFeat;
        if (!_feats.TryGetValue(grant.Feat, out var feat) || feat.Category != FeatCategory.Origin)
        {
            throw new InvalidDataException($"{context} : « {grant.Feat} » n'est pas un don d'origine.");
        }

        // Un choix fixé par l'historique (Acolyte : Initié à la magie, liste du clerc) est un choix du don,
        // avec autant d'options que le don en demande, et des options que ce choix permet.
        foreach (var (key, options) in grant.FixedChoices)
        {
            var choice = feat.Choices.SingleOrDefault(c => c.Key == key)
                ?? throw new InvalidDataException($"{context} : le don « {feat.Slug} » n'a pas de choix « {key} ».");
            if (options.Count != choice.Count)
            {
                throw new InvalidDataException($"{context} : le choix « {key} » du don « {feat.Slug} » demande {choice.Count} option(s), {options.Count} fixée(s).");
            }

            if (KnownOptions(choice, context, lineages: null, subclasses: null) is { } known)
            {
                options.ToList().ForEach(option => Require(known, option, $"{context} : option fixée du choix « {key} »"));
            }
        }
    }

    public void Check(FeatDefinition feat)
    {
        var context = $"feats.json, {feat.Slug}";
        CheckFeatures(feat.Benefits, context);
        CheckChoices(feat.Choices, context);
        if (feat.RepeatChoiceKey is { } key && (!feat.Repeatable || feat.Choices.All(c => c.Key != key)))
        {
            throw new InvalidDataException($"{context} : repeatChoiceKey « {key} » demande un don répétable qui a ce choix.");
        }
    }

    public void Check(ClassDefinition definition)
    {
        var context = $"classes.json, {definition.Slug}";
        CheckProficiencies(definition.Proficiencies, context);
        HashSet<string> subclasses = [.. definition.Subclasses.Select(s => s.Slug)];

        foreach (var level in definition.Levels)
        {
            CheckFeatures(level.Features, $"{context}, niveau {level.Level}");
            CheckChoices(level.Choices, $"{context}, niveau {level.Level}", subclasses: subclasses);
        }

        foreach (var subclass in definition.Subclasses)
        {
            foreach (var level in subclass.Levels)
            {
                CheckFeatures(level.Features, $"{context}, {subclass.Slug}, niveau {level.Level}");
                CheckChoices(level.Choices, $"{context}, {subclass.Slug}, niveau {level.Level}");
            }
        }
    }

    private void CheckFeatures(IEnumerable<FeatureDefinition> features, string context)
    {
        foreach (var feature in features)
        {
            CheckProficiencies(feature.Effects.OfType<ProficiencyEffect>(), $"{context}, {feature.Slug}");
            foreach (var spell in feature.Spells)
            {
                Require(_spells, spell.Spell, $"{context}, {feature.Slug} : sort accordé");
            }
        }
    }

    private void CheckProficiencies(IEnumerable<ProficiencyEffect> proficiencies, string context)
    {
        foreach (var proficiency in proficiencies)
        {
            var known = proficiency.Kind switch
            {
                ProficiencyKind.Skill => _skills,
                ProficiencyKind.SavingThrow => _abilities,
                ProficiencyKind.Armor => _armorCategories,
                ProficiencyKind.Weapon => _weapons,
                ProficiencyKind.Tool => _tools,
                ProficiencyKind.Language => _languages,
                _ => throw new InvalidDataException($"{context} : maîtrise de type inconnu {proficiency.Kind}."),
            };
            Require(known, proficiency.Slug, $"{context} : maîtrise {proficiency.Kind}");
        }
    }

    private void CheckChoices(
        IReadOnlyList<ChoiceDefinition> choices,
        string context,
        HashSet<string>? lineages = null,
        HashSet<string>? subclasses = null)
    {
        var duplicate = choices.GroupBy(c => c.Key).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
        {
            throw new InvalidDataException($"{context} : deux choix ont la clé « {duplicate.Key} ».");
        }

        foreach (var choice in choices)
        {
            var what = $"{context} : option du choix « {choice.Key} »";

            // Un choix d'options porte ses options lui-même, sous forme de capacités.
            if (choice.Kind == ChoiceKind.Option)
            {
                if (choice.Options.Count > 0 || choice.Features.Count < 2)
                {
                    throw new InvalidDataException($"{context} : le choix « {choice.Key} » déclare ses options dans features (au moins 2), pas dans options.");
                }

                CheckFeatures(choice.Features, $"{context}, {choice.Key}");
                continue;
            }

            var known = KnownOptions(choice, context, lineages, subclasses);
            if (choice.Kind is ChoiceKind.Lineage or ChoiceKind.Subclass && known!.Count == 0)
            {
                throw new InvalidDataException($"{context} : choix « {choice.Key} » sans {(choice.Kind == ChoiceKind.Lineage ? "lignée" : "sous-classe")} déclarée.");
            }

            if (known is not null)
            {
                choice.Options.ToList().ForEach(option => Require(known, option, what));
            }
        }
    }

    /// <summary>Les slugs qu'un choix peut proposer. null : options produites par l'importeur lui-même (taille).</summary>
    private HashSet<string>? KnownOptions(
        ChoiceDefinition choice,
        string context,
        HashSet<string>? lineages,
        HashSet<string>? subclasses) => choice.Kind switch
        {
            ChoiceKind.Skill or ChoiceKind.Expertise => _skills,
            ChoiceKind.SkillOrTool => _skillsAndTools,
            ChoiceKind.Tool => _tools,
            ChoiceKind.Language => _languages,
            ChoiceKind.Cantrip => _cantrips,
            ChoiceKind.Spell => _spells,
            ChoiceKind.SpellList => _spellcastingClasses,
            ChoiceKind.SpellcastingAbility or ChoiceKind.AbilityScoreIncrease => _abilities,
            ChoiceKind.Feat => _featSlugs,
            ChoiceKind.Lineage => lineages ?? throw new InvalidDataException($"{context} : choix de lignée hors d'une espèce."),
            ChoiceKind.Subclass => subclasses ?? throw new InvalidDataException($"{context} : choix de sous-classe hors d'une classe."),
            ChoiceKind.WeaponMastery => _masteryWeapons,
            ChoiceKind.Size => null,
            _ => throw new InvalidDataException($"{context} : choix « {choice.Key} » de type {choice.Kind} non vérifié."),
        };

    private static void Require(HashSet<string> known, string slug, string what)
    {
        if (!known.Contains(slug))
        {
            throw new InvalidDataException($"{what} inconnue : « {slug} ».");
        }
    }
}
