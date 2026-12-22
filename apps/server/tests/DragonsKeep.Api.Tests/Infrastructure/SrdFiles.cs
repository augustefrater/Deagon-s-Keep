using DragonsKeep.SrdImport;

namespace DragonsKeep.Api.Tests.Infrastructure;

/// <summary>Le snapshot et les compléments du dépôt, et des copies modifiables pour les tests d'import.</summary>
internal static class SrdFiles
{
    public const string SnapshotName = "open5e-srd-2024-50dbe59";

    /// <summary>Les vrais fichiers de data/, retrouvés en remontant depuis le dossier de sortie des tests.</summary>
    public static SrdImportSource Repository { get; } = FindRepository();

    private static SrdImportSource FindRepository()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            var data = Path.Combine(directory.FullName, "data");
            if (Directory.Exists(Path.Combine(data, "srd", SnapshotName)))
            {
                return new SrdImportSource(Path.Combine(data, "srd", SnapshotName), Path.Combine(data, "effects"));
            }
        }

        throw new DirectoryNotFoundException($"data/srd/{SnapshotName} introuvable au-dessus de {AppContext.BaseDirectory}.");
    }
}

/// <summary>
/// Copie temporaire du snapshot et des compléments, à modifier pour un test, supprimée à la fin.
/// Son dossier de snapshot a un nom unique : il sert à retrouver la version importée depuis cette copie.
/// </summary>
internal sealed class SrdCopy : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"dk-srd-{Guid.NewGuid():N}");

    public SrdCopy()
    {
        SnapshotName = $"snapshot-{Guid.NewGuid():N}";
        Source = new SrdImportSource(Path.Combine(_root, SnapshotName), Path.Combine(_root, "effects"));
        CopyDirectory(SrdFiles.Repository.SnapshotDirectory, Source.SnapshotDirectory);
        CopyDirectory(SrdFiles.Repository.EffectsDirectory, Source.EffectsDirectory);
    }

    public string SnapshotName { get; }

    public SrdImportSource Source { get; }

    public string SnapshotFile(string name) => Path.Combine(Source.SnapshotDirectory, name);

    public string EffectsFile(string name) => Path.Combine(Source.EffectsDirectory, name);

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private static void CopyDirectory(string from, string to)
    {
        Directory.CreateDirectory(to);
        foreach (var file in Directory.EnumerateFiles(from))
        {
            File.Copy(file, Path.Combine(to, Path.GetFileName(file)));
        }
    }
}
