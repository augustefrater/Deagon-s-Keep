using DragonsKeep.Rules.Definitions;

namespace DragonsKeep.Infrastructure.Rules;

/// <summary>Sort (table rules.spells). Niveau, école et classes sont copiés en colonnes pour filtrer.</summary>
public sealed class SpellEntry : RulesEntry<SpellDefinition>
{
    /// <summary>0 pour un sort mineur, 1 à 9 sinon (smallint en base).</summary>
    public short Level { get; init; }

    public required string School { get; init; }

    /// <summary>Slugs des classes dont la liste contient ce sort (text[] en base) : « sorts de barde de niveau 1 ».</summary>
    public required List<string> ClassSlugs { get; init; }
}
