using System.Security.Cryptography;
using System.Text;

namespace DragonsKeep.SrdImport;

/// <summary>
/// SHA-256 du contenu importé : les fichiers .json du snapshot et de data/effects/.
/// Même contenu, même checksum, quel que soit l'ordre de lecture du disque ou le système (fins de ligne
/// fixées en LF par .gitattributes). Les .md (SOURCE.md, licence) n'entrent pas dans le calcul :
/// corriger la documentation ne crée pas de nouvelle version.
/// </summary>
internal static class SrdChecksum
{
    public static string Compute(string snapshotDirectory, string effectsDirectory)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Append(hash, "snapshot", snapshotDirectory);
        Append(hash, "effects", effectsDirectory);
        return Convert.ToHexStringLower(hash.GetHashAndReset());
    }

    private static void Append(IncrementalHash hash, string label, string directory)
    {
        var files = Directory.EnumerateFiles(directory, "*.json", SearchOption.AllDirectories)
            .Select(path => (Path: path, Name: Path.GetRelativePath(directory, path).Replace('\\', '/')))
            .OrderBy(file => file.Name, StringComparer.Ordinal);

        foreach (var file in files)
        {
            var content = File.ReadAllBytes(file.Path);
            // Le dossier, le nom et la taille avant le contenu : renommer ou déplacer un fichier change aussi
            // le checksum, et la frontière entre deux fichiers ne peut pas être ambiguë.
            hash.AppendData(Encoding.UTF8.GetBytes($"{label}/{file.Name}:{content.Length}\n"));
            hash.AppendData(content);
        }
    }
}
