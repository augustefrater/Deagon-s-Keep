using System.Text.Json;
using DragonsKeep.Rules.Definitions;

namespace DragonsKeep.Rules.Characters;

/// <summary>
/// Lit la valeur d'un choix de type <see cref="ChoiceKind.AbilityScoreIncrease"/> : { "cha": 2, "wis": 1 }.
/// Count points à répartir, au plus 2 par caractéristique, parmi les options si elles sont données :
/// 3 points = +2/+1 ou +1/+1/+1 (historique), 2 points = +2 ou +1/+1 (amélioration de caractéristiques).
/// </summary>
internal static class AbilityIncreases
{
    public const int MaxPerAbility = 2;

    /// <summary>Les points répartis, ou null si la valeur est absente ou invalide (l'erreur est ajoutée).</summary>
    public static IReadOnlyDictionary<Ability, int>? Read(
        ChoiceDefinition choice,
        JsonElement? value,
        string path,
        List<CharacterError> errors)
    {
        var options = choice.Options.Count > 0 ? choice.Options : [.. AbilityCodes.All.Order(StringComparer.Ordinal)];
        var message = $"Distribute {choice.Count} point(s) among {string.Join(", ", options)}, at most {MaxPerAbility} per ability.";
        if (value is not { ValueKind: JsonValueKind.Object } element)
        {
            errors.Add(value is null or { ValueKind: JsonValueKind.Null }
                ? new CharacterError(path, CharacterErrorCodes.ChoiceMissing, message, options)
                : new CharacterError(path, CharacterErrorCodes.ChoiceInvalid, message, options));
            return null;
        }

        var increases = new Dictionary<Ability, int>();
        foreach (var property in element.EnumerateObject())
        {
            if (!AbilityCodes.TryParse(property.Name, out var ability)
                || !options.Contains(property.Name)
                || !property.Value.TryGetInt32(out var points)
                || points is < 1 or > MaxPerAbility)
            {
                errors.Add(new CharacterError($"{path}.{property.Name}", CharacterErrorCodes.ChoiceInvalid, message, options));
                return null;
            }

            increases[ability] = points;
        }

        var total = increases.Values.Sum();
        if (total != choice.Count)
        {
            // Moins de points que prévu : il en reste à répartir. Plus : le choix est faux.
            errors.Add(new CharacterError(path, total < choice.Count ? CharacterErrorCodes.ChoiceMissing : CharacterErrorCodes.ChoiceInvalid, message, options));
            return null;
        }

        return increases;
    }
}
