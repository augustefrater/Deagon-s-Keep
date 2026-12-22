using DragonsKeep.Rules.Definitions;

namespace DragonsKeep.Infrastructure.Rules;

/// <summary>Don (table rules.feats). La catégorie est copiée en colonne : l'assistant propose les dons d'origine, les dons généraux…</summary>
public sealed class FeatEntry : RulesEntry<FeatDefinition>
{
    public FeatCategory Category { get; init; }
}
