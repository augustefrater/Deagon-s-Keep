using System.Text.Json;
using DragonsKeep.Rules.Definitions;

namespace DragonsKeep.Rules.Characters;

/// <summary>
/// Valide les choix du build contre ceux que les données déclarent, dans l'ordre de l'assistant : espèce,
/// historique et son don d'origine, langues, puis chaque niveau de classe (et de sous-classe). Le moteur ne
/// connaît aucune classe ni aucun don : tout vient des <see cref="ChoiceDefinition"/>.
/// Les maîtrises (dans <see cref="CharacterChoices"/>) et les caractéristiques sont suivies au fil des choix : une compétence déjà
/// maîtrisée n'est plus proposée, un prérequis de don se juge sur les valeurs atteintes à ce niveau.
/// </summary>
internal sealed class ChoiceResolver
{
    public const string OriginFeatKey = "originFeat";

    /// <summary>Langues choisies à la création, en plus du Commun (règle de création du SRD 5.2.1).</summary>
    public const int CreationLanguages = 2;

    private readonly Ruleset _ruleset;
    private readonly List<CharacterError> _errors;
    private readonly CharacterChoices _result = new();
    private readonly Dictionary<Ability, int>? _scores;
    private SpeciesDefinition? _species;
    private ClassDefinition? _class;
    private SubclassDefinition? _subclass;

    private ChoiceResolver(Ruleset ruleset, List<CharacterError> errors, IReadOnlyDictionary<Ability, int>? baseScores)
    {
        _ruleset = ruleset;
        _errors = errors;
        _scores = baseScores?.ToDictionary(pair => pair.Key, pair => pair.Value);
    }

    // baseScores null (valeurs de base manquantes) : les prérequis de caractéristique ne sont pas jugés.
    // level 0 (classe inutilisable) : les niveaux de classe ne sont pas lus.
    public static CharacterChoices Resolve(
        CharacterBuild build,
        Ruleset ruleset,
        SpeciesDefinition? species,
        BackgroundDefinition? background,
        ClassDefinition? @class,
        int level,
        IReadOnlyDictionary<Ability, int>? baseScores,
        List<CharacterError> errors)
    {
        var resolver = new ChoiceResolver(ruleset, errors, baseScores) { _species = species, _class = @class };

        // Ce qui est donné sans choix est connu avant tout choix : une compétence de l'historique ne se rechoisit pas.
        resolver.AddProficiencies(background?.Proficiencies ?? []);
        resolver.AddProficiencies(@class?.Proficiencies ?? []);

        if (species is not null)
        {
            resolver.Grant(species.Traits, species.Slug);
            var context = new ChoiceContext(species.Slug, 1, null);
            resolver.ResolveChoices(species.Choices, build.SpeciesChoices, "speciesChoices", context);
            resolver.CheckUnknownKeys(species.Choices, build.SpeciesChoices, "speciesChoices");
        }

        if (background is not null)
        {
            resolver.ResolveBackground(build, background);
        }

        resolver.ResolveLanguages(build.Languages);

        if (@class is not null)
        {
            for (var classLevel = 1; classLevel <= level; classLevel++)
            {
                resolver.ResolveClassLevel(@class, build.Classes[0].Levels[classLevel - 1], classLevel);
            }
        }

        return resolver._result;
    }

    private void ResolveBackground(CharacterBuild build, BackgroundDefinition background)
    {
        var context = new ChoiceContext(background.Slug, 1, null);
        ResolveChoices(background.Choices, build.BackgroundChoices, "backgroundChoices", context);
        CheckUnknownKeys(background.Choices, build.BackgroundChoices, "backgroundChoices", OriginFeatKey);

        // Le don d'origine est imposé par l'historique : le build n'en porte que les choix restants.
        var value = build.BackgroundChoices.TryGetValue(OriginFeatKey, out var element) ? element : (JsonElement?)null;
        TakeFeat(null, value, $"backgroundChoices.{OriginFeatKey}", context, background.OriginFeat);
    }

    /// <summary>Le Commun, plus deux langues standard au choix.</summary>
    private void ResolveLanguages(IReadOnlyList<string> languages)
    {
        var standard = _ruleset.Languages.Values.Where(l => l.Standard && !_result.Languages.Contains(l.Slug)).Select(l => l.Slug).ToHashSet(StringComparer.Ordinal);
        var message = $"Choose {CreationLanguages} standard languages, besides Common.";
        var chosen = new List<string>();
        for (var i = 0; i < languages.Count; i++)
        {
            var slug = languages[i];
            if (!_ruleset.Languages.ContainsKey(slug))
            {
                _errors.Add(new CharacterError($"languages[{i}]", CharacterErrorCodes.UnknownReference, $"Unknown language '{slug}'."));
            }
            else if (!standard.Contains(slug) || chosen.Contains(slug))
            {
                _errors.Add(new CharacterError($"languages[{i}]", CharacterErrorCodes.ChoiceInvalid, message, Sorted(standard)));
            }
            else
            {
                chosen.Add(slug);
            }
        }

        if (languages.Count < CreationLanguages)
        {
            _errors.Add(new CharacterError("languages", CharacterErrorCodes.ChoiceMissing, message, Sorted(standard.Except(chosen))));
        }
        else if (languages.Count > CreationLanguages)
        {
            _errors.Add(new CharacterError("languages", CharacterErrorCodes.ChoiceInvalid, message));
        }

        _result.Languages.UnionWith(chosen);
    }

    /// <summary>
    /// Un niveau de classe : ses aptitudes et ses choix, puis ceux de la sous-classe à ce niveau. Les sorts mineurs
    /// et maîtrises d'armes ne sont pas déclarés comme choix : ils se déduisent de la table (colonne qui augmente).
    /// </summary>
    private void ResolveClassLevel(ClassDefinition @class, ClassLevelBuild build, int level)
    {
        var path = $"classes[0].levels[{level - 1}].choices";
        var definition = @class.Levels[level - 1];
        var previous = level > 1 ? @class.Levels[level - 2] : null;
        var choices = definition.Choices.ToList();
        if (@class.Spellcasting is not null && definition.Cantrips - (previous?.Cantrips ?? 0) is int cantrips and > 0)
        {
            choices.Add(new ChoiceDefinition { Key = "cantrips", Kind = ChoiceKind.Cantrip, Count = cantrips });
        }

        if (definition.WeaponMasteries - (previous?.WeaponMasteries ?? 0) is int masteries and > 0)
        {
            choices.Add(new ChoiceDefinition { Key = "weaponMasteries", Kind = ChoiceKind.WeaponMastery, Count = masteries });
        }

        Grant(definition.Features, @class.Slug);
        ResolveChoices(choices, build.Choices, path, new ChoiceContext(@class.Slug, level, @class.Slug));

        // La sous-classe, choisie au niveau 3, apporte ses aptitudes et ses choix à partir de ce niveau.
        if (_subclass?.Levels.SingleOrDefault(l => l.Level == level) is { } subclassLevel)
        {
            Grant(subclassLevel.Features, _subclass.Slug);
            ResolveChoices(subclassLevel.Choices, build.Choices, path, new ChoiceContext(_subclass.Slug, level, @class.Slug));
            choices.AddRange(subclassLevel.Choices);
        }

        CheckUnknownKeys(choices, build.Choices, path);
    }

    /// <summary>Les choix d'une liste, dans l'ordre déclaré : la liste de sorts d'un don passe avant ses sorts.</summary>
    private List<ResolvedChoice> ResolveChoices(
        IEnumerable<ChoiceDefinition> choices,
        IReadOnlyDictionary<string, JsonElement> values,
        string path,
        ChoiceContext context)
    {
        var resolved = new List<ResolvedChoice>();
        foreach (var choice in choices)
        {
            var value = values.TryGetValue(choice.Key, out var element) ? element : (JsonElement?)null;
            var choicePath = $"{path}.{choice.Key}";
            switch (choice.Kind)
            {
                case ChoiceKind.AbilityScoreIncrease:
                    ResolveIncrease(choice, value, choicePath);
                    break;
                case ChoiceKind.Feat:
                    TakeFeat(choice, value, choicePath, context, grant: null);
                    break;
                default:
                    if (ResolveSlugs(choice, value, choicePath, context) is { } slugs)
                    {
                        var result = new ResolvedChoice(choicePath, context.Source, choice, slugs);
                        resolved.Add(result);
                        _result.Choices.Add(result);
                        Apply(result, ref context);
                    }

                    break;
            }
        }

        return resolved;
    }

    /// <summary>Une augmentation de caractéristiques : le plafond (20, ou 30 pour une faveur épique) se juge sur les valeurs atteintes.</summary>
    private void ResolveIncrease(ChoiceDefinition choice, JsonElement? value, string path)
    {
        if (AbilityIncreases.Read(choice, value, path, _errors) is not { } points)
        {
            return;
        }

        var maximum = choice.ScoreMaximum ?? AbilityScores.Maximum;
        if (_scores is not null && points.FirstOrDefault(p => _scores[p.Key] + p.Value > maximum) is { Key: var ability, Value: > 0 })
        {
            _errors.Add(new CharacterError($"{path}.{AbilityCodes.Code(ability)}", CharacterErrorCodes.ChoiceInvalid, $"This would raise {AbilityCodes.Code(ability)} above {maximum}."));
            return;
        }

        _result.Increases.Add(new AbilityIncrease(points, maximum));
        if (_scores is not null)
        {
            foreach (var (increased, added) in points)
            {
                _scores[increased] += added;
            }
        }
    }

    /// <summary>
    /// Un don : choisi (choice donné) ou imposé par l'historique (grant donné). Vérifie qu'il est permis
    /// (options, prérequis, répétition), accorde ses bénéfices et valide ses propres choix.
    /// </summary>
    private void TakeFeat(ChoiceDefinition? choice, JsonElement? value, string path, ChoiceContext context, FeatGrant? grant)
    {
        var selection = ChoiceValues.IsMissing(value) ? new FeatSelection(null, new Dictionary<string, JsonElement>()) : ChoiceValues.ReadFeat(value!.Value);
        if (selection is null)
        {
            _errors.Add(new CharacterError(path, CharacterErrorCodes.ChoiceInvalid, "A feat is chosen as { \"feat\": slug, \"choices\": { … } }."));
            return;
        }

        FeatDefinition? feat;
        if (grant is not null)
        {
            feat = _ruleset.Feats[grant.Feat];
            if (selection.Feat is not null && selection.Feat != grant.Feat)
            {
                _errors.Add(new CharacterError($"{path}.feat", CharacterErrorCodes.ChoiceInvalid, $"This background gives the feat '{grant.Feat}'."));
            }
        }
        else
        {
            var character = FeatCharacterAt(context.Level);
            var allowed = FeatRules.Allowed(choice!, character);
            if (selection.Feat is null)
            {
                _errors.Add(new CharacterError(path, CharacterErrorCodes.ChoiceMissing, "Choose a feat.", Sorted(allowed)));
                return;
            }

            if (!_ruleset.Feats.TryGetValue(selection.Feat, out feat) || !allowed.Contains(feat.Slug))
            {
                var reason = feat is null ? "Unknown feat." : FeatRules.Unmet(feat, character) ?? "This feat is not an option here.";
                _errors.Add(new CharacterError($"{path}.feat", feat is null ? CharacterErrorCodes.UnknownReference : CharacterErrorCodes.ChoiceInvalid, reason, Sorted(allowed)));
                return;
            }
        }

        Grant(feat.Benefits, feat.Slug);

        // Les choix fixés par l'historique sont faits ; le joueur fait les autres.
        var fixedChoices = grant?.FixedChoices ?? new Dictionary<string, IReadOnlyList<string>>();
        var featContext = context with { Source = feat.Slug };
        var choices = new Dictionary<string, IReadOnlyList<string>>();
        foreach (var fixedChoice in feat.Choices.Where(c => fixedChoices.ContainsKey(c.Key)))
        {
            var result = new ResolvedChoice($"{path}.choices.{fixedChoice.Key}", feat.Slug, fixedChoice, fixedChoices[fixedChoice.Key]);
            _result.Choices.Add(result);
            choices[fixedChoice.Key] = result.Slugs;
            Apply(result, ref featContext);
            if (selection.Choices.ContainsKey(fixedChoice.Key))
            {
                _errors.Add(new CharacterError(result.Path, CharacterErrorCodes.ChoiceInvalid, "This choice is already made by your background."));
            }
        }

        var open = feat.Choices.Where(c => !fixedChoices.ContainsKey(c.Key)).ToList();
        foreach (var resolved in ResolveChoices(open, selection.Choices, $"{path}.choices", featContext))
        {
            choices[resolved.Definition.Key] = resolved.Slugs;
        }

        CheckUnknownKeys(feat.Choices, selection.Choices, $"{path}.choices", [.. fixedChoices.Keys]);

        if (FeatRules.RepeatedChoice(feat, choices, _result.Feats) is { } key)
        {
            _errors.Add(new CharacterError($"{path}.choices.{key}", CharacterErrorCodes.ChoiceInvalid, $"Each time you take {feat.Name}, choose a different {key}."));
        }

        _result.Feats.Add(new TakenFeat(path, context.Source, context.Level, feat, choices));
    }

    /// <summary>Ce que les prérequis d'un don regardent, à ce niveau : <see cref="FeatRules"/> n'a pas d'état.</summary>
    private FeatCharacter FeatCharacterAt(int level) => new(_ruleset, _class, level, _scores, _result.Feats);

    /// <summary>
    /// Un choix de slugs : le bon nombre, sans doublon, parmi les options permises. Renvoie les slugs, ou null
    /// si le choix est absent ou faux (l'erreur est ajoutée avec les options restantes).
    /// </summary>
    private IReadOnlyList<string>? ResolveSlugs(ChoiceDefinition choice, JsonElement? value, string path, ChoiceContext context)
    {
        var allowed = AllowedOptions(choice, context);
        var message = $"Choose {choice.Count} ({choice.Kind}).";
        if (ChoiceValues.IsMissing(value))
        {
            _errors.Add(new CharacterError(path, CharacterErrorCodes.ChoiceMissing, message, Sorted(allowed)));
            return null;
        }

        if (ChoiceValues.ReadSlugs(value!.Value) is not { } slugs)
        {
            _errors.Add(new CharacterError(path, CharacterErrorCodes.ChoiceInvalid, $"{message} Give a slug or a list of slugs.", Sorted(allowed)));
            return null;
        }

        var valid = true;
        for (var i = 0; i < slugs.Count; i++)
        {
            if (!allowed.Contains(slugs[i]) || slugs.Take(i).Contains(slugs[i]))
            {
                var elementPath = value.Value.ValueKind == JsonValueKind.Array ? $"{path}[{i}]" : path;
                var reason = IsKnownProficiency(choice.Kind, slugs[i]) ? $"Already proficient in '{slugs[i]}'." : $"'{slugs[i]}' is not an option here.";
                _errors.Add(new CharacterError(elementPath, CharacterErrorCodes.ChoiceInvalid, reason, Sorted(allowed)));
                valid = false;
            }
        }

        if (!valid)
        {
            return null;
        }

        if (slugs.Count != choice.Count)
        {
            _errors.Add(slugs.Count < choice.Count
                ? new CharacterError(path, CharacterErrorCodes.ChoiceMissing, message, Sorted(allowed.Except(slugs)))
                : new CharacterError(path, CharacterErrorCodes.ChoiceInvalid, message));
            return null;
        }

        return slugs;
    }

    /// <summary>Les options d'un choix : celles qu'il déclare, ou tout élément de son type ; moins ce qui est déjà acquis.</summary>
    private HashSet<string> AllowedOptions(ChoiceDefinition choice, ChoiceContext context)
    {
        IEnumerable<string> Declared(IEnumerable<string> all) => choice.Options.Count > 0 ? choice.Options : all;

        var options = choice.Kind switch
        {
            ChoiceKind.Skill => Declared(_ruleset.Skills.Keys).Except(_result.Skills),
            ChoiceKind.Tool => Declared(Tools()).Except(_result.Tools),
            ChoiceKind.SkillOrTool => Declared(_ruleset.Skills.Keys.Concat(Tools())).Except(_result.Skills).Except(_result.Tools),
            // L'Expertise porte sur une compétence déjà maîtrisée.
            ChoiceKind.Expertise => Declared(_ruleset.Skills.Keys).Where(_result.Skills.Contains).Except(_result.Expertise),
            ChoiceKind.Language => Declared(_ruleset.Languages.Keys).Except(_result.Languages),
            ChoiceKind.Cantrip => Declared(SpellsOf(context.SpellList, 0, 0)),
            ChoiceKind.Spell => Declared(SpellsOf(context.SpellList, 1, choice.MaxSpellLevel ?? 9)),
            ChoiceKind.SpellList => Declared(_ruleset.Classes.Values.Where(c => c.Spellcasting is not null).Select(c => c.Slug)),
            ChoiceKind.SpellcastingAbility => Declared(AbilityCodes.All),
            ChoiceKind.Subclass => Declared(_class?.Subclasses.Select(s => s.Slug) ?? []),
            ChoiceKind.Lineage => Declared(_species?.Lineages.Select(l => l.Slug) ?? []),
            ChoiceKind.WeaponMastery => Declared(_ruleset.Items.Values.Where(i => i.Weapon?.Mastery is not null).Select(i => i.Slug)).Except(_result.WeaponMasteries),
            ChoiceKind.Option => choice.Features.Select(f => f.Slug),
            ChoiceKind.Size => choice.Options,
            _ => throw new InvalidOperationException($"Choice kind {choice.Kind} is not a list of slugs."),
        };
        return options.ToHashSet(StringComparer.Ordinal);
    }

    /// <summary>Ce qu'un choix fait apporte : maîtrise, lignée, sous-classe, option, ou la liste de sorts des choix suivants.</summary>
    private void Apply(ResolvedChoice choice, ref ChoiceContext context)
    {
        switch (choice.Definition.Kind)
        {
            case ChoiceKind.Skill:
                _result.Skills.UnionWith(choice.Slugs);
                break;
            case ChoiceKind.Tool:
                _result.Tools.UnionWith(choice.Slugs);
                break;
            case ChoiceKind.SkillOrTool:
                _result.Skills.UnionWith(choice.Slugs.Where(_ruleset.Skills.ContainsKey));
                _result.Tools.UnionWith(choice.Slugs.Where(s => !_ruleset.Skills.ContainsKey(s)));
                break;
            case ChoiceKind.Expertise:
                _result.Expertise.UnionWith(choice.Slugs);
                break;
            case ChoiceKind.Language:
                _result.Languages.UnionWith(choice.Slugs);
                break;
            case ChoiceKind.WeaponMastery:
                _result.WeaponMasteries.UnionWith(choice.Slugs);
                break;
            case ChoiceKind.SpellList:
                context = context with { SpellList = choice.Slugs[0] };
                break;
            case ChoiceKind.Lineage:
                var lineage = _species!.Lineages.Single(l => l.Slug == choice.Slugs[0]);
                Grant(lineage.Traits, lineage.Slug);
                break;
            case ChoiceKind.Subclass:
                _subclass = _class!.Subclasses.Single(s => s.Slug == choice.Slugs[0]);
                break;
            case ChoiceKind.Option:
                Grant(choice.Definition.Features.Where(f => choice.Slugs.Contains(f.Slug)), choice.Source);
                break;
        }
    }

    /// <summary>Une clé du build qu'aucun choix ne déclare : faute de frappe, ou choix d'un autre niveau.</summary>
    private void CheckUnknownKeys(IEnumerable<ChoiceDefinition> choices, IReadOnlyDictionary<string, JsonElement> values, string path, params string[] allowed)
    {
        var declared = choices.Select(c => c.Key).Concat(allowed).ToHashSet(StringComparer.Ordinal);
        foreach (var key in values.Keys.Where(k => !declared.Contains(k)))
        {
            _errors.Add(new CharacterError($"{path}.{key}", CharacterErrorCodes.ChoiceInvalid, "This choice is not offered here.", Sorted(declared.Except(allowed))));
        }
    }

    private void Grant(IEnumerable<FeatureDefinition> features, string source)
    {
        foreach (var feature in features)
        {
            _result.Features.Add(new GrantedFeature(feature, source));
            AddProficiencies(feature.Effects.OfType<ProficiencyEffect>());
        }
    }

    private void AddProficiencies(IEnumerable<ProficiencyEffect> proficiencies)
    {
        foreach (var proficiency in proficiencies)
        {
            var known = proficiency.Kind switch
            {
                ProficiencyKind.Skill => _result.Skills,
                ProficiencyKind.Tool => _result.Tools,
                ProficiencyKind.Language => _result.Languages,
                ProficiencyKind.Armor => _result.Armor,
                ProficiencyKind.Weapon => _result.Weapons,
                // Les jets de sauvegarde sont des caractéristiques : la fiche les lit dans la classe et les effets.
                ProficiencyKind.SavingThrow => null,
                _ => throw new ArgumentOutOfRangeException(nameof(proficiencies), proficiency.Kind, "Unknown proficiency kind."),
            };
            known?.Add(proficiency.Slug);
        }
    }

    private bool IsKnownProficiency(ChoiceKind kind, string slug) => kind switch
    {
        ChoiceKind.Skill => _result.Skills.Contains(slug),
        ChoiceKind.Tool => _result.Tools.Contains(slug),
        ChoiceKind.SkillOrTool => _result.Skills.Contains(slug) || _result.Tools.Contains(slug),
        ChoiceKind.Language => _result.Languages.Contains(slug),
        _ => false,
    };

    private IEnumerable<string> Tools() => _ruleset.Items.Values.Where(i => i.Category == "tools").Select(i => i.Slug);

    /// <summary>Les sorts d'une liste de classe, de niveau minLevel à maxLevel. Liste inconnue (pas encore choisie) : aucun.</summary>
    private IEnumerable<string> SpellsOf(string? spellList, int minLevel, int maxLevel) =>
        spellList is null
            ? []
            : _ruleset.Spells.Values.Where(s => s.Level >= minLevel && s.Level <= maxLevel && s.Classes.Contains(spellList)).Select(s => s.Slug);

    private static List<string> Sorted(IEnumerable<string> options) => [.. options.Order(StringComparer.Ordinal)];

    /// <summary>
    /// D'où vient un choix : Source est le slug de ce qui le demande (espèce, historique, classe, sous-classe, don),
    /// Level le niveau du personnage à ce moment, SpellList la liste des sorts proposés (la classe, ou celle d'un don).
    /// </summary>
    private sealed record ChoiceContext(string Source, int Level, string? SpellList);
}
