using DragonsKeep.Rules.Characters;

namespace DragonsKeep.Infrastructure.Characters;

/// <summary>
/// Personnage (table campaign.characters). Le build et l'état sont des documents jsonb lus par le moteur ;
/// la fiche n'est jamais stockée, elle est recalculée à chaque lecture. Level est la seule valeur calculée
/// stockée : on filtre et on affiche des listes avec, sans évaluer chaque personnage.
/// </summary>
public sealed class Character : IHasTimestamps
{
    public const int NameMaxLength = 100;

    /// <summary>Vérifiée par l'API seulement : une borne contre les abus, pas une règle des données (colonne text).</summary>
    public const int NotesMaxLength = 10_000;

    public Guid Id { get; init; } = Guid.CreateVersion7();

    public Guid OwnerId { get; set; }

    /// <summary>Null tant que le personnage n'est rattaché à aucune campagne.</summary>
    public Guid? CampaignId { get; set; }

    /// <summary>La version des règles du personnage, fixée à sa création : son build est validé contre elle.</summary>
    public Guid RulesetVersionId { get; set; }

    public required string Name { get; set; }

    public CharacterStatus Status { get; set; } = CharacterStatus.Draft;

    /// <summary>Réécrit par le moteur à chaque sauvegarde du build.</summary>
    public int Level { get; set; } = 1;

    /// <summary>Remplacé en entier à chaque écriture (record immuable) : EF détecte le changement par référence.</summary>
    public CharacterBuild Build { get; set; } = new();

    /// <summary>Null tant que le personnage est un brouillon ; créé à la finalisation.</summary>
    public CharacterState? State { get; set; }

    /// <summary>Notes privées du propriétaire : jamais sélectionnées pour un autre utilisateur.</summary>
    public string Notes { get; set; } = "";

    /// <summary>Colonne système xmin de PostgreSQL : change à chaque écriture de la ligne (concurrence optimiste).</summary>
    public uint Version { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}

/// <summary>Brouillon tant qu'il n'est pas finalisé ; prêt ensuite, avec un état de jeu.</summary>
public enum CharacterStatus
{
    Draft,
    Ready,
}
