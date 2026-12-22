using System.Text.Json;
using DragonsKeep.Infrastructure.Rules;
using DragonsKeep.Rules;
using DragonsKeep.Rules.Definitions;

namespace DragonsKeep.SrdImport;

/// <summary>
/// Vérifie que chaque slug cité par un complément existe dans le contenu importé : une compétence, un outil,
/// une langue ou un sort mal orthographié ferait sinon échouer le moteur bien plus tard, chez un joueur.
/// </summary>
internal sealed class ReferenceCheck
{
    // « str », « dex »… : l'orthographe JSON de l'enum, pour rester synchronisé avec DragonsKeep.Rules.
    private static readonly HashSet<string> _abilities =
        [.. Enum.GetValues<Ability>().Select(a => JsonSerializer.Serialize(a, RulesJson.Options).Trim('"'))];

    private static readonly HashSet<string> _armorCategories = ["light", "medium", "heavy", "shield"];

    private readonly HashSet<string> _skills;
    private readonly HashSet<string> _languages;
    private readonly HashSet<string> _spells;
    private readonly HashSet<string> _cantrips;
    private readonly HashSet<string> _tools;
    private readonly HashSet<string> _weapons;
    private readonly HashSet<string> _masteryWeapons;

    public ReferenceCheck(
        IEnumerable<SkillEntry> skills,
        IEnumerable<LanguageEntry> languages,
        IEnumerable<SpellEntry> spells,
        IEnumerable<ItemEntry> items)
    {
        _skills = [.. skills.Select(s => s.Slug)];
        _languages = [.. languages.Select(l => l.Slug)];
        _spells = [.. spells.Select(s => s.Slug)];
        _cantrips = [.. spells.Where(s => s.Level == 0).Select(s => s.Slug)];
        _tools = [.. items.Where(i => i.Category == "tools").Select(i => i.Slug)];
        // Une maîtrise d'arme porte sur une catégorie (« simple », « martial ») ou sur une arme précise.
        _weapons = ["simple", "martial", .. items.Where(i => i.Data.Weapon is not null).Select(i => i.Slug)];
        _masteryWeapons = [.. items.Where(i => i.Data.Weapon?.Mastery is not null).Select(i => i.Slug)];
    }

    public void Check(SpeciesDefinition species)
    {
        var context = $"species.json, {species.Slug}";
        CheckFeatures(species.Traits, context);
        CheckSpells(species.Spells, context);
        CheckChoices(species.Choices, context, [.. species.Lineages.Select(l => l.Slug)]);

        foreach (var lineage in species.Lineages)
        {
            CheckFeatures(lineage.Traits, $"{context}, {lineage.Slug}");
            CheckSpells(lineage.Spells, $"{context}, {lineage.Slug}");
        }
    }

    public void Check(BackgroundDefinition background)
    {
        var context = $"backgrounds.json, {background.Slug}";
        foreach (var proficiency in background.Proficiencies)
        {
            CheckProficiency(proficiency, context);
        }

        CheckChoices(background.Choices, context, lineages: []);
        // TODO (import des dons) : vérifier OriginFeat.Feat contre rules.feats.
    }

    private void CheckFeatures(IEnumerable<FeatureDefinition> features, string context)
    {
        foreach (var proficiency in features.SelectMany(f => f.Effects).OfType<ProficiencyEffect>())
        {
            CheckProficiency(proficiency, context);
        }
    }

    private void CheckProficiency(ProficiencyEffect proficiency, string context)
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

    private void CheckSpells(IEnumerable<GrantedSpell> spells, string context)
    {
        foreach (var spell in spells)
        {
            Require(_spells, spell.Spell, $"{context} : sort accordé");
        }
    }

    private void CheckChoices(IReadOnlyList<ChoiceDefinition> choices, string context, HashSet<string> lineages)
    {
        var duplicate = choices.GroupBy(c => c.Key).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
        {
            throw new InvalidDataException($"{context} : deux choix ont la clé « {duplicate.Key} ».");
        }

        foreach (var choice in choices)
        {
            if (choice.Kind == ChoiceKind.Lineage && lineages.Count == 0)
            {
                throw new InvalidDataException($"{context} : choix « {choice.Key} » de lignée sans lignée déclarée.");
            }

            // null : options pas encore vérifiables (dons, listes de sorts et sous-classes arrivent avec leurs imports),
            // ou produites par l'importeur lui-même (taille).
            HashSet<string>? known = choice.Kind switch
            {
                ChoiceKind.Skill or ChoiceKind.Expertise => _skills,
                ChoiceKind.Tool => _tools,
                ChoiceKind.Language => _languages,
                ChoiceKind.Cantrip => _cantrips,
                ChoiceKind.Spell => _spells,
                ChoiceKind.SpellcastingAbility or ChoiceKind.AbilityScoreIncrease => _abilities,
                ChoiceKind.Lineage => lineages,
                ChoiceKind.WeaponMastery => _masteryWeapons,
                _ => null,
            };

            if (known is null)
            {
                continue;
            }

            foreach (var option in choice.Options)
            {
                Require(known, option, $"{context} : option du choix « {choice.Key} »");
            }
        }
    }

    private static void Require(HashSet<string> known, string slug, string what)
    {
        if (!known.Contains(slug))
        {
            throw new InvalidDataException($"{what} inconnue : « {slug} ».");
        }
    }
}
