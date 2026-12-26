using System.Text.Json;

namespace DragonsKeep.Rules.Characters;

/// <summary>Lecture des valeurs JSON des choix, dont la forme dépend du type déclaré par les données.</summary>
internal static class ChoiceValues
{
    /// <summary>Un slug (« high-elf ») ou une liste de slugs. null si la forme est fausse.</summary>
    public static IReadOnlyList<string>? ReadSlugs(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.String => [value.GetString()!],
        JsonValueKind.Array when value.EnumerateArray().All(e => e.ValueKind == JsonValueKind.String) =>
            [.. value.EnumerateArray().Select(e => e.GetString()!)],
        _ => null,
    };

    /// <summary>
    /// Un don choisi : { "feat": "alert", "choices": { … } }. Feat peut manquer quand le don est imposé
    /// (le don d'origine de l'historique). null si la forme est fausse.
    /// </summary>
    public static FeatSelection? ReadFeat(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        string? feat = null;
        var choices = new Dictionary<string, JsonElement>();
        foreach (var property in value.EnumerateObject())
        {
            switch (property.Name)
            {
                case "feat" when property.Value.ValueKind == JsonValueKind.String:
                    feat = property.Value.GetString();
                    break;
                case "choices" when property.Value.ValueKind == JsonValueKind.Object:
                    choices = property.Value.EnumerateObject().ToDictionary(p => p.Name, p => p.Value);
                    break;
                default:
                    return null;
            }
        }

        return new FeatSelection(feat, choices);
    }

    public static bool IsMissing(JsonElement? value) => value is null or { ValueKind: JsonValueKind.Null };
}

internal sealed record FeatSelection(string? Feat, IReadOnlyDictionary<string, JsonElement> Choices);
