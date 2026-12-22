using DragonsKeep.Infrastructure.Rules;
using DragonsKeep.Rules.Definitions;

namespace DragonsKeep.Infrastructure.Configurations.Rules;

// Rien de plus que la configuration commune : category est une colonne text ordinaire.
internal sealed class ItemEntryConfiguration() : RulesEntryConfiguration<ItemEntry, ItemDefinition>("items");
