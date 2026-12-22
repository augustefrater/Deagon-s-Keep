using DragonsKeep.Infrastructure.Rules;
using DragonsKeep.Rules.Definitions;
using DragonsKeep.SrdImport.Source;

namespace DragonsKeep.SrdImport.Content;

/// <summary>
/// Historiques. La source les décrit en texte (« Insight and Religion », « Magic Initiate (Cleric) ») :
/// le texte est gardé pour l'affichage, les données lues par le moteur viennent de data/effects/backgrounds.json.
/// </summary>
internal static class BackgroundImport
{
    public static List<BackgroundEntry> Read(SnapshotReader snapshot, string effectsDirectory, Guid rulesetVersionId)
    {
        var backgrounds = snapshot.Read<NamedFields>("Background.json");
        var benefits = snapshot.ReadChildren<BackgroundBenefitFields>("BackgroundBenefit.json", backgrounds.Select(b => b.Pk));
        var complements = Complements.Read<BackgroundComplement>(
            effectsDirectory, "backgrounds.json", backgrounds.Select(r => SnapshotReader.Slug(r.Pk)));

        return [.. backgrounds.Select(r =>
        {
            var slug = SnapshotReader.Slug(r.Pk);
            var complement = complements[slug];
            var background = new BackgroundDefinition
            {
                Slug = slug,
                Name = r.Fields.Name,
                // Les lignes de l'historique telles que le SRD les écrit, équipement compris :
                // « - **Skill Proficiencies:** Insight and Religion ».
                Description = string.Join("\n", benefits[r.Pk].Select(b => $"- **{b.Fields.Name}:** {b.Fields.Desc}")),
                Proficiencies = complement.Proficiencies,
                OriginFeat = complement.OriginFeat,
                Choices = complement.Choices,
            };
            return new BackgroundEntry { RulesetVersionId = rulesetVersionId, Slug = slug, Name = background.Name, Data = background };
        })];
    }

    private sealed record BackgroundComplement
    {
        public required IReadOnlyList<ProficiencyEffect> Proficiencies { get; init; }

        public required FeatGrant OriginFeat { get; init; }

        public required IReadOnlyList<ChoiceDefinition> Choices { get; init; }
    }
}
