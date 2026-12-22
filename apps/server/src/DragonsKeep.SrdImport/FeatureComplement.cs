using DragonsKeep.Rules.Definitions;

namespace DragonsKeep.SrdImport;

/// <summary>
/// Ce qu'un complément ajoute à une capacité de la source (trait d'espèce, aptitude de classe) :
/// ses effets et ses sorts accordés. Le nom et le texte restent ceux de la source.
/// </summary>
internal sealed record FeatureComplement
{
    public IReadOnlyList<EffectDefinition> Effects { get; init; } = [];

    public IReadOnlyList<GrantedSpell> Spells { get; init; } = [];
}
