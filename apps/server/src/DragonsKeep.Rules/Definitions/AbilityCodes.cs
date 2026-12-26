using System.Text.Json;

namespace DragonsKeep.Rules.Definitions;

/// <summary>
/// Codes des caractéristiques (« str », « dex »…) : l'orthographe JSON de l'enum <see cref="Ability"/>,
/// la même dans la source, les compléments, le build et les réponses de l'API.
/// </summary>
public static class AbilityCodes
{
    private static readonly Dictionary<Ability, string> _codes =
        Enum.GetValues<Ability>().ToDictionary(a => a, a => JsonSerializer.Serialize(a, RulesJson.Options).Trim('"'));

    private static readonly Dictionary<string, Ability> _abilities =
        _codes.ToDictionary(pair => pair.Value, pair => pair.Key, StringComparer.Ordinal);

    public static IReadOnlySet<string> All { get; } = _abilities.Keys.ToHashSet(StringComparer.Ordinal);

    public static string Code(Ability ability) => _codes[ability];

    public static bool TryParse(string code, out Ability ability) => _abilities.TryGetValue(code, out ability);

    /// <summary>Pour les données de l'importeur : un code inconnu est une erreur de la source.</summary>
    public static Ability Parse(string code) =>
        TryParse(code, out var ability) ? ability : throw new InvalidDataException($"Caractéristique inconnue « {code} ».");
}
