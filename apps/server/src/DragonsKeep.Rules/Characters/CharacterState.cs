namespace DragonsKeep.Rules.Characters;

/// <summary>
/// L'état de jeu (colonne state), créé à la finalisation et modifié par les actions. Pas de PV max, de CA
/// ni d'emplacements totaux : le moteur les recalcule depuis le build.
/// </summary>
public sealed record CharacterState
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;

    public required HitPointsState Hp { get; init; }

    public int HitPointDiceUsed { get; init; }

    /// <summary>Emplacements dépensés, par niveau de sort (clé JSON « 1 », « 2 »…).</summary>
    public IReadOnlyDictionary<int, int> SpellSlotsUsed { get; init; } = new Dictionary<int, int>();

    public IReadOnlyList<string> Conditions { get; init; } = [];

    public IReadOnlyList<InventoryLine> Inventory { get; init; } = [];

    public Money Money { get; init; } = new();
}

public sealed record HitPointsState
{
    public required int Current { get; init; }

    public int Temporary { get; init; }
}

/// <summary>Une ligne d'inventaire. Id est un UUID v7 donné par le serveur, pour la désigner dans les actions.</summary>
public sealed record InventoryLine
{
    public required Guid Id { get; init; }

    public required string Item { get; init; }

    public required int Quantity { get; init; }

    /// <summary>Armure ou bouclier porté : c'est ce que le moteur lit pour la CA.</summary>
    public bool Equipped { get; init; }
}

public sealed record Money
{
    public int Cp { get; init; }

    public int Sp { get; init; }

    public int Ep { get; init; }

    public int Gp { get; init; }

    public int Pp { get; init; }
}
