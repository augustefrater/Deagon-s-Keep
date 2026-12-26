using DragonsKeep.Rules.Definitions;

namespace DragonsKeep.Rules.Characters;

/// <summary>
/// Les capacités que le personnage a sans rien choisir : les traits de son espèce et les aptitudes de sa classe
/// jusqu'à son niveau. Lignée, sous-classe, options et dons s'y ajouteront avec la validation des choix.
/// </summary>
internal static class GrantedFeatures
{
    public static IEnumerable<FeatureDefinition> Of(SpeciesDefinition species, ClassDefinition @class, int level) =>
        species.Traits.Concat(@class.Levels.Where(l => l.Level <= level).SelectMany(l => l.Features));
}
