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
        // Un enfant sans document (trait, bénéfice) suit son parent, vérifié lui aussi.
        var foreign = records.FirstOrDefault(r => DocumentOf(r.Fields) is { } document && document != Document);
        if (foreign is not null)
        {
            var document = DocumentOf(foreign.Fields);
            throw new InvalidDataException(
                $"{fileName} : {foreign.Pk} vient du document « {document} », pas de « {Document} ».");
        }

        return records;
    }

    private static string? DocumentOf(SourceFields fields) => fields switch
    {
        DocumentFields documentFields => documentFields.Document,
        ChildFields childFields => childFields.Document,
        _ => null,
    };

    /// <summary>
    /// Enregistrements enfants (traits, bénéfices, aptitudes) groupés par clé de parent. Un enfant dont le parent
    /// n'est pas dans <paramref name="parents"/> fait échouer l'import : il serait sinon ignoré sans bruit.
    /// </summary>
    public ILookup<string, SourceRecord<TFields>> ReadChildren<TFields>(string fileName, IEnumerable<string> parents)
        where TFields : ChildFields
    {
        var children = Read<TFields>(fileName).ToLookup(r => r.Fields.Parent);
        var parentKeys = parents.ToHashSet(StringComparer.Ordinal);
        var orphan = children.FirstOrDefault(group => !parentKeys.Contains(group.Key));
        return orphan is null
            ? children
            : throw new InvalidDataException($"{fileName} : parent « {orphan.Key} » inconnu.");
    }

    /// <summary>
    /// Slug d'un enregistrement enfant : le dernier segment de sa clé. Les slugs n'utilisent que des tirets,
    /// les « _ » séparent les parents : « srd-2024_dwarf_dwarven-toughness » → « dwarven-toughness »,
    /// « srd-2024_cleric_life-domain_preserve-life » → « preserve-life ».
    /// </summary>
    public static string ChildSlug(string pk) => Slug(pk).Split('_')[^1];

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
