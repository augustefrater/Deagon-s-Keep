using System.Text.Json;
using DragonsKeep.Rules;
using DragonsKeep.Rules.Definitions;

namespace DragonsKeep.SrdImport;

/// <summary>
/// Codes des caractéristiques (« str », « dex »…) : l'orthographe JSON de l'enum <see cref="Ability"/>,
/// la même que dans la source et dans les compléments.
/// </summary>
internal static class AbilityCodes
{
    public static IReadOnlySet<string> All { get; } =
        Enum.GetValues<Ability>().Select(a => JsonSerializer.Serialize(a, RulesJson.Options).Trim('"')).ToHashSet();

    public static Ability Parse(string code) =>
        All.Contains(code)
            ? JsonSerializer.Deserialize<Ability>($"\"{code}\"", RulesJson.Options)
            : throw new InvalidDataException($"Caractéristique inconnue « {code} ».");
}
