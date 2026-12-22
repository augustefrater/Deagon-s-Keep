using DragonsKeep.Rules.Definitions;

namespace DragonsKeep.Infrastructure.Rules;

/// <summary>Objet (table rules.items). La catégorie de la source (weapon, armor…) est copiée en colonne pour filtrer.</summary>
public sealed class ItemEntry : RulesEntry<ItemDefinition>
{
    public required string Category { get; init; }
}
