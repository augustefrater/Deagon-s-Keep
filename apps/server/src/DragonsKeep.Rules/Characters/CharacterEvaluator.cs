namespace DragonsKeep.Rules.Characters;

/// <summary>Le résultat d'une évaluation. La fiche calculée s'y ajoute avec les fonctionnalités suivantes.</summary>
public sealed record CharacterEvaluation(IReadOnlyList<CharacterError> Errors);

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
            return new CharacterEvaluation(errors);
        }

        if (state is not null && state.SchemaVersion != CharacterState.CurrentSchemaVersion)
        {
            errors.Add(new CharacterError("state.schemaVersion", CharacterErrorCodes.UnsupportedSchemaVersion, $"Unsupported state schema version {state.SchemaVersion}."));
            return new CharacterEvaluation(errors);
        }

        // Dans l'ordre des champs du build, qui est celui de l'assistant de création.
        CheckRequired(errors, "species", build.Species, ruleset.Species, "a species");
        CheckRequired(errors, "background", build.Background, ruleset.Backgrounds, "a background");
        CheckReferences(errors, "languages", build.Languages, ruleset.Languages, "language");
        if (build.AbilityScores is null)
        {
            errors.Add(new CharacterError("abilityScores", CharacterErrorCodes.ChoiceMissing, "Choose how to generate ability scores."));
        }

        CheckClasses(errors, build.Classes, ruleset);
        if (state is not null)
        {
            CheckReferences(errors, "state.inventory", state.Inventory.Select(l => l.Item).ToList(), ruleset.Items, "item", suffix: ".item");
        }

        return new CharacterEvaluation(errors);
    }

    private static void CheckClasses(List<CharacterError> errors, IReadOnlyList<ClassBuild> classes, Ruleset ruleset)
    {
        if (classes.Count == 0)
        {
            errors.Add(Missing("classes", "Choose a class.", ruleset.Classes.Keys));
            return;
        }

        if (classes.Count > 1)
        {
            errors.Add(new CharacterError("classes", CharacterErrorCodes.MulticlassNotSupported, "Multiclassing is not supported yet: choose a single class."));
        }

        for (var i = 0; i < classes.Count; i++)
        {
            var path = $"classes[{i}]";
            var build = classes[i];
            CheckRequired(errors, $"{path}.class", build.Class, ruleset.Classes, "a class");
            CheckReferences(errors, $"{path}.preparedSpells", build.PreparedSpells, ruleset.Spells, "spell");
            CheckReferences(errors, $"{path}.spellbook", build.Spellbook ?? [], ruleset.Spells, "spell");

            // Création au niveau 1, puis un niveau à la fois : les niveaux vont de 1 à n, sans trou ni doublon.
            if (build.Levels.Count == 0)
            {
                errors.Add(new CharacterError($"{path}.levels", CharacterErrorCodes.ChoiceMissing, "Take level 1 in this class."));
            }
            else if (build.Levels.Count > MaxLevel || build.Levels.Where((level, index) => level.Level != index + 1).Any())
            {
                errors.Add(new CharacterError($"{path}.levels", CharacterErrorCodes.InvalidLevels, $"Class levels must go from 1 to at most {MaxLevel}, in order."));
            }
        }
    }

    /// <summary>Un slug obligatoire : absent, l'erreur propose toutes les options ; inconnu, elle le dit.</summary>
    private static void CheckRequired<TDefinition>(
        List<CharacterError> errors,
        string path,
        string? slug,
        IReadOnlyDictionary<string, TDefinition> known,
        string what)
    {
        if (string.IsNullOrEmpty(slug))
        {
            errors.Add(Missing(path, $"Choose {what}.", known.Keys));
        }
        else if (!known.ContainsKey(slug))
        {
            errors.Add(new CharacterError(path, CharacterErrorCodes.UnknownReference, $"Unknown slug '{slug}'."));
        }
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
