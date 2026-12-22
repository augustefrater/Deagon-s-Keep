namespace DragonsKeep.Rules.Definitions;

/// <summary>
/// Base des définitions importées du SRD (une ligne d'une table rules.*, colonne data).
/// Slug et Name sont aussi des colonnes de la table, copiées à l'import pour filtrer et indexer :
/// le document jsonb reste complet, et le moteur le reçoit sans la ligne qui le contient.
/// </summary>
public abstract record RulesDefinition
{
    /// <summary>Version du format, convertie à la lecture si elle change (règle 3.2.4).</summary>
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;

    /// <summary>Identifiant stable dans une version des règles, ex. « magic-initiate ».</summary>
    public required string Slug { get; init; }

    public required string Name { get; init; }
}
