using DragonsKeep.Rules.Definitions;

namespace DragonsKeep.Rules.Characters;

/// <summary>
/// Les règles d'accès aux dons, sans état : quels dons un choix permet, quel prérequis manque, quel choix d'un
/// don répétable doit changer. Le <see cref="ChoiceResolver"/> leur passe ce qu'il a suivi jusqu'au niveau où
/// le don est pris (<see cref="FeatCharacter"/>).
/// </summary>
internal static class FeatRules
{
    /// <summary>Les dons permis par un choix : ses options, ou tout don dont le personnage remplit les prérequis.</summary>
    public static HashSet<string> Allowed(ChoiceDefinition choice, FeatCharacter character)
    {
        var candidates = choice.Options.Count > 0
            ? choice.Options.Select(slug => character.Ruleset.Feats[slug])
            : character.Ruleset.Feats.Values;
        return candidates
            .Where(f => Unmet(f, character) is null)
            .Select(f => f.Slug)
            .ToHashSet(StringComparer.Ordinal);
    }

    /// <summary>Le prérequis non rempli, en clair ; null si le don est permis à ce niveau.</summary>
    public static string? Unmet(FeatDefinition feat, FeatCharacter character)
    {
        if (!feat.Repeatable && character.Taken.Any(t => t.Feat.Slug == feat.Slug))
        {
            return $"{feat.Name} can be taken only once.";
        }

        if (feat.Prerequisite is not { } prerequisite)
        {
            return null;
        }

        if (prerequisite.MinimumLevel > character.Level)
        {
            return $"{feat.Name} requires level {prerequisite.MinimumLevel}.";
        }

        // Valeurs de base inconnues : le prérequis ne peut pas être jugé, il le sera quand elles seront données.
        if (prerequisite.Abilities.Count > 0 && character.Scores is { } scores
            && !prerequisite.Abilities.Any(a => scores[a] >= prerequisite.AbilityMinimum))
        {
            return $"{feat.Name} requires {string.Join(" or ", prerequisite.Abilities.Select(AbilityCodes.Code))} {prerequisite.AbilityMinimum}.";
        }

        if (prerequisite.RequiresSpellcasting && character.Class?.Spellcasting is null)
        {
            return $"{feat.Name} requires the Spellcasting feature.";
        }

        // L'aptitude Style de combat : un niveau atteint de la classe propose un choix parmi les dons de style de combat.
        if (prerequisite.RequiresFightingStyle
            && character.Class?.Levels.Take(character.Level).Any(l => l.Choices.Any(c => IsFightingStyleChoice(c, character.Ruleset))) != true)
        {
            return $"{feat.Name} requires the Fighting Style feature.";
        }

        return null;
    }

    /// <summary>
    /// La clé du choix qui devait changer (<see cref="FeatDefinition.RepeatChoiceKey"/>) si ce don a déjà été pris
    /// avec la même valeur : Initié à la magie, une autre liste de sorts à chaque fois. Null sinon.
    /// </summary>
    public static string? RepeatedChoice(FeatDefinition feat, IReadOnlyDictionary<string, IReadOnlyList<string>> choices, IEnumerable<TakenFeat> taken)
    {
        if (feat.RepeatChoiceKey is not { } key || !choices.TryGetValue(key, out var value))
        {
            return null;
        }

        return taken.Any(t => t.Feat.Slug == feat.Slug && t.Choices.TryGetValue(key, out var earlier) && earlier.SequenceEqual(value))
            ? key
            : null;
    }

    private static bool IsFightingStyleChoice(ChoiceDefinition choice, Ruleset ruleset) =>
        choice.Kind == ChoiceKind.Feat && choice.Options.Count > 0
        && choice.Options.All(slug => ruleset.Feats[slug].Category == FeatCategory.FightingStyle);
}

/// <summary>
/// Ce que les prérequis d'un don regardent, au moment où il est pris : la classe, le niveau atteint, les
/// caractéristiques à ce niveau (null si les valeurs de base manquent) et les dons déjà pris.
/// </summary>
internal sealed record FeatCharacter(
    Ruleset Ruleset,
    ClassDefinition? Class,
    int Level,
    IReadOnlyDictionary<Ability, int>? Scores,
    IReadOnlyList<TakenFeat> Taken);
