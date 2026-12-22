namespace DragonsKeep.Infrastructure;

/// <summary>
/// Schémas PostgreSQL de l'unique base de données.
/// Le schéma « play » sera ajouté avec ses premières tables.
/// </summary>
public static class Schemas
{
    public const string Identity = "identity";

    public const string Campaign = "campaign";

    // Contenu de règles importé (SRD) : en lecture seule pour l'application.
    public const string Rules = "rules";
}
