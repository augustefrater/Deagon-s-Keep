using System.Text.Json;

namespace DragonsKeep.SrdImport.Source;

/// <summary>
/// Lit les fichiers du snapshot Open5e : des fixtures Django (model, pk, fields), un fichier par modèle.
/// Seuls les champs déclarés dans les classes de Source/SourceFields.cs sont lus, les autres sont ignorés.
/// </summary>
internal sealed class SnapshotReader(string directory)
{
    /// <summary>Document Open5e du SRD 5.2.1. Tout autre document (contenu tiers) est refusé.</summary>
    public const string Document = "srd-2024";

    private const string SlugPrefix = Document + "_";

    // La source est en snake_case (« higher_level ») ; un champ attendu absent ou null fait échouer la lecture.
    private static readonly JsonSerializerOptions _options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        RespectNullableAnnotations = true,
    };

    public IReadOnlyList<SourceRecord<TFields>> Read<TFields>(string fileName)
        where TFields : SourceFields
    {
        using var stream = File.OpenRead(Path.Combine(directory, fileName));
        var records = JsonSerializer.Deserialize<List<SourceRecord<TFields>>>(stream, _options)
            ?? throw new InvalidDataException($"{fileName} est vide.");

        // Le dossier copié ne contient que du SRD : on le vérifie quand même, enregistrement par enregistrement.
        var foreign = records.FirstOrDefault(r => r.Fields.Document != Document);
        if (foreign is not null)
        {
            throw new InvalidDataException(
                $"{fileName} : {foreign.Pk} vient du document « {foreign.Fields.Document} », pas de « {Document} ».");
        }

        return records;
    }

    /// <summary>« srd-2024_bard » → « bard ».</summary>
    public static string Slug(string pk) =>
        pk.StartsWith(SlugPrefix, StringComparison.Ordinal)
            ? pk[SlugPrefix.Length..]
            : throw new InvalidDataException($"Clé « {pk} » sans le préfixe « {SlugPrefix} ».");
}

internal sealed class SourceRecord<TFields>
{
    public required string Pk { get; init; }

    public required TFields Fields { get; init; }
}
