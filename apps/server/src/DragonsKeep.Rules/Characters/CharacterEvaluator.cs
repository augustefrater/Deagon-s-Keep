using DragonsKeep.Rules.Definitions;

namespace DragonsKeep.Rules.Characters;

/// <summary>Le résultat d'une évaluation. Sheet est null tant que le build est trop incomplet pour la calculer.</summary>
public sealed record CharacterEvaluation(CharacterSheet? Sheet, IReadOnlyList<CharacterError> Errors);

/// <summary>
/// Le point d'entrée du moteur : à partir du build, de l'état et des définitions de la version, la fiche et
/// les erreurs. Sans effet de bord : même entrée, même résultat. Les erreurs ne bloquent pas un brouillon,
/// seule la finalisation en exige zéro.
/// </summary>
public static class CharacterEvaluator
{
    public const int MaxLevel = 20;

    public static CharacterEvaluation Evaluate(CharacterBuild build, CharacterState? state, Ruleset ruleset)
    {
        var errors = new List<CharacterError>();

        // Un format inconnu ne se lit pas à moitié : rien d'autre n'est vérifié.
        if (build.SchemaVersion != CharacterBuild.CurrentSchemaVersion)
        {
            errors.Add(new CharacterError("schemaVersion", CharacterErrorCodes.UnsupportedSchemaVersion, $"Unsupported build schema version {build.SchemaVersion}."));
            return new CharacterEvaluation(null, errors);
        }

        if (state is not null && state.SchemaVersion != CharacterState.CurrentSchemaVersion)
        {
            errors.Add(new CharacterError("state.schemaVersion", CharacterErrorCodes.UnsupportedSchemaVersion, $"Unsupported state schema version {state.SchemaVersion}."));
            return new CharacterEvaluation(null, errors);
        }

        var species = Require(errors, "species", build.Species, ruleset.Species, "a species");
        var background = Require(errors, "background", build.Background, ruleset.Backgrounds, "a background");

        IReadOnlyDictionary<Ability, int>? baseScores = null;
        if (build.AbilityScores is null)
        {
            errors.Add(new CharacterError("abilityScores", CharacterErrorCodes.ChoiceMissing, "Choose how to generate ability scores."));
        }
        else
        {
            baseScores = AbilityScores.ReadBase(build.AbilityScores, errors);
        }

        var (@class, level) = CheckClasses(errors, build.Classes, ruleset);
        var choices = ChoiceResolver.Resolve(build, ruleset, species, background, @class, level, baseScores, errors);
        if (state is not null)
        {
            CheckReferences(errors, "state.inventory", [.. state.Inventory.Select(l => l.Item)], ruleset.Items, "item", suffix: ".item");
        }

        // La fiche demande une espèce, un historique, une classe valide et les six valeurs de base.
        var sheet = species is null || background is null || @class is null || baseScores is null
            ? null
            : ComputeSheet(@class, level, baseScores, choices);

        // Dans l'ordre des champs du build, qui est celui de l'assistant de création (tri stable : à l'intérieur
        // d'un champ, l'ordre de validation est gardé).
        return new CharacterEvaluation(sheet, [.. errors.OrderBy(e => FieldRank(e.Path))]);
    }

    private static readonly string[] _fieldOrder =
        ["schemaVersion", "species", "speciesChoices", "background", "backgroundChoices", "languages", "abilityScores", "classes", "state"];

    private static int FieldRank(string path)
    {
        var field = path.Split('.', '[')[0];
        var rank = Array.IndexOf(_fieldOrder, field);
        return rank < 0 ? _fieldOrder.Length : rank;
    }

    private static CharacterSheet ComputeSheet(
        ClassDefinition @class,
        int level,
        IReadOnlyDictionary<Ability, int> baseScores,
        CharacterChoices choices)
    {
        var features = choices.Features.Select(f => f.Feature).ToList();
        var scores = AbilityScores.Compute(baseScores, choices.Increases, features.SelectMany(f => f.Effects).OfType<ModifierEffect>());
        var proficiencyBonus = ProficiencyBonus(level);

        // Jets de sauvegarde maîtrisés : ceux de la classe (la première, en multiclassage), plus les effets.
        var savingThrows = @class.SavingThrows.ToHashSet();
        foreach (var effect in features.SelectMany(f => f.Effects).OfType<ProficiencyEffect>().Where(e => e.Kind == ProficiencyKind.SavingThrow))
        {
            savingThrows.Add(AbilityCodes.Parse(effect.Slug));
        }

        return new CharacterSheet
        {
            Level = level,
            ProficiencyBonus = proficiencyBonus,
            Abilities = scores.ToDictionary(
                pair => pair.Key,
                pair =>
                {
                    var modifier = AbilityScores.Modifier(pair.Value);
                    var proficient = savingThrows.Contains(pair.Key);
                    return new AbilitySheet(pair.Value, modifier, modifier + (proficient ? proficiencyBonus : 0), proficient);
                }),
        };
    }

    /// <summary>+2 aux niveaux 1 à 4, puis +1 tous les 4 niveaux : +6 aux niveaux 17 à 20.</summary>
    public static int ProficiencyBonus(int level) => 2 + ((level - 1) / 4);

    /// <summary>La classe et le niveau, ou (null, 0) si la structure des classes ne permet pas de calculer la fiche.</summary>
    private static (ClassDefinition? Class, int Level) CheckClasses(List<CharacterError> errors, IReadOnlyList<ClassBuild> classes, Ruleset ruleset)
    {
        if (classes.Count == 0)
        {
            errors.Add(Missing("classes", "Choose a class.", ruleset.Classes.Keys));
            return (null, 0);
        }

        if (classes.Count > 1)
        {
            errors.Add(new CharacterError("classes", CharacterErrorCodes.MulticlassNotSupported, "Multiclassing is not supported yet: choose a single class."));
        }

        var validLevels = true;
        for (var i = 0; i < classes.Count; i++)
        {
            var path = $"classes[{i}]";
            var build = classes[i];
            Require(errors, $"{path}.class", build.Class, ruleset.Classes, "a class");
            CheckReferences(errors, $"{path}.preparedSpells", build.PreparedSpells, ruleset.Spells, "spell");
            CheckReferences(errors, $"{path}.spellbook", build.Spellbook ?? [], ruleset.Spells, "spell");

            // Création au niveau 1, puis un niveau à la fois : les niveaux vont de 1 à n, sans trou ni doublon.
            if (build.Levels.Count == 0)
            {
                errors.Add(new CharacterError($"{path}.levels", CharacterErrorCodes.ChoiceMissing, "Take level 1 in this class."));
                validLevels = false;
            }
            else if (build.Levels.Count > MaxLevel || build.Levels.Where((level, index) => level.Level != index + 1).Any())
            {
                errors.Add(new CharacterError($"{path}.levels", CharacterErrorCodes.InvalidLevels, $"Class levels must go from 1 to at most {MaxLevel}, in order."));
                validLevels = false;
            }
        }

        return classes.Count == 1 && validLevels && ruleset.Classes.TryGetValue(classes[0].Class, out var definition)
            ? (definition, classes[0].Levels.Count)
            : (null, 0);
    }

    /// <summary>Un slug obligatoire : absent, l'erreur propose toutes les options ; inconnu, elle le dit.</summary>
    private static TDefinition? Require<TDefinition>(
        List<CharacterError> errors,
        string path,
        string? slug,
        IReadOnlyDictionary<string, TDefinition> known,
        string what)
        where TDefinition : class
    {
        if (string.IsNullOrEmpty(slug))
        {
            errors.Add(Missing(path, $"Choose {what}.", known.Keys));
            return null;
        }

        if (!known.TryGetValue(slug, out var definition))
        {
            errors.Add(new CharacterError(path, CharacterErrorCodes.UnknownReference, $"Unknown slug '{slug}'."));
        }

        return definition;
    }

    private static void CheckReferences<TDefinition>(
        List<CharacterError> errors,
        string path,
        IReadOnlyList<string> slugs,
        IReadOnlyDictionary<string, TDefinition> known,
        string what,
        string suffix = "")
    {
        for (var i = 0; i < slugs.Count; i++)
        {
            if (!known.ContainsKey(slugs[i]))
            {
                errors.Add(new CharacterError($"{path}[{i}]{suffix}", CharacterErrorCodes.UnknownReference, $"Unknown {what} '{slugs[i]}'."));
            }
        }
    }

    /// <summary>Les options sont triées : même build, mêmes erreurs, dans le même ordre.</summary>
    private static CharacterError Missing(string path, string message, IEnumerable<string> options) =>
        new(path, CharacterErrorCodes.ChoiceMissing, message, [.. options.Order(StringComparer.Ordinal)]);
}
