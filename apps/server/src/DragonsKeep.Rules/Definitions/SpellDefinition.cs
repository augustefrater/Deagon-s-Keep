namespace DragonsKeep.Rules.Definitions;

/// <summary>
/// Sort (table rules.spells). Level, School et Classes sont aussi des colonnes, pour le filtre
/// « sorts de barde de niveau 1 » de l'assistant. Les champs textuels servent à l'affichage.
/// </summary>
public sealed record SpellDefinition : RulesDefinition
{
    /// <summary>0 pour un sort mineur, 1 à 9 sinon.</summary>
    public required int Level { get; init; }

    public required string School { get; init; }

    /// <summary>Slugs des classes dont la liste contient ce sort.</summary>
    public required IReadOnlyList<string> Classes { get; init; }

    public required string CastingTime { get; init; }

    public required string Range { get; init; }

    public required string Duration { get; init; }

    public required bool Concentration { get; init; }

    public required bool Ritual { get; init; }

    /// <summary>Composantes : « V, S, M (a bit of fur) ».</summary>
    public required string Components { get; init; }

    public required string Description { get; init; }

    public string? HigherLevels { get; init; }
}
