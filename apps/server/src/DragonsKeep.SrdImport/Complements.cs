using System.Text.Json;
using DragonsKeep.Rules;

namespace DragonsKeep.SrdImport;

/// <summary>
/// Compléments écrits à la main dans data/effects/ : un objet JSON par fichier, une entrée par slug de la source.
/// </summary>
internal static class Complements
{
    /// <summary>
    /// Lit un fichier de compléments avec les options strictes de DragonsKeep.Rules (champ inconnu ou manquant :
    /// échec), et vérifie qu'il couvre exactement les slugs de la source.
    /// </summary>
    public static Dictionary<string, T> Read<T>(string effectsDirectory, string fileName, IEnumerable<string> sourceSlugs)
    {
        var complements = Read<T>(effectsDirectory, fileName);
        Match(fileName, complements, sourceSlugs);
        return complements;
    }

    /// <summary>
    /// Lit un fichier de données sans équivalent dans la source (langues : un simple tableau dans le texte du SRD).
    /// Seules les options strictes protègent contre une faute de frappe.
    /// </summary>
    public static Dictionary<string, T> Read<T>(string effectsDirectory, string fileName)
    {
        using var stream = File.OpenRead(Path.Combine(effectsDirectory, fileName));
        return JsonSerializer.Deserialize<Dictionary<string, T>>(stream, RulesJson.Options)
            ?? throw new InvalidDataException($"{fileName} est vide.");
    }

    /// <summary>
    /// Vérifie que des compléments couvrent exactement les slugs de la source : un slug sans complément ferait
    /// une donnée incomplète, un complément sans slug est une faute de frappe.
    /// </summary>
    public static IReadOnlyDictionary<string, T> Match<T>(
        string context,
        IReadOnlyDictionary<string, T> complements,
        IEnumerable<string> sourceSlugs)
    {
        var expected = sourceSlugs.ToHashSet(StringComparer.Ordinal);
        var missing = expected.Where(slug => !complements.ContainsKey(slug)).Order(StringComparer.Ordinal).ToList();
        var unknown = complements.Keys.Where(slug => !expected.Contains(slug)).Order(StringComparer.Ordinal).ToList();

        if (missing.Count > 0)
        {
            throw new InvalidDataException($"{context} : aucun complément pour {string.Join(", ", missing)}.");
        }

        if (unknown.Count > 0)
        {
            throw new InvalidDataException($"{context} : slugs absents de la source : {string.Join(", ", unknown)}.");
        }

        return complements;
    }
}
