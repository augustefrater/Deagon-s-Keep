using System.Text.RegularExpressions;
using DragonsKeep.Infrastructure.Rules;
using DragonsKeep.Rules.Definitions;
using DragonsKeep.SrdImport.Source;

namespace DragonsKeep.SrdImport.Content;

/// <summary>
/// Espèces : nom, taille, vitesse et texte des traits depuis la source ; effets, choix, lignées et sorts
/// depuis data/effects/species.json.
/// </summary>
internal static partial class SpeciesImport
{
    public static List<SpeciesEntry> Read(SnapshotReader snapshot, string effectsDirectory, Guid rulesetVersionId)
    {
        var species = snapshot.Read<NamedFields>("Species.json");
        var traits = snapshot.ReadChildren<SpeciesTraitFields>("SpeciesTrait.json", species);
        var complements = Complements.Read<SpeciesComplement>(
            effectsDirectory, "species.json", species.Select(r => SnapshotReader.Slug(r.Pk)));

        return [.. species.Select(r =>
        {
            var slug = SnapshotReader.Slug(r.Pk);
            var definition = ToDefinition(slug, r.Fields.Name, [.. traits[r.Pk].OrderBy(t => t.Fields.Order)], complements[slug]);
            return new SpeciesEntry { RulesetVersionId = rulesetVersionId, Slug = slug, Name = definition.Name, Data = definition };
        })];
    }

    private static SpeciesDefinition ToDefinition(
        string slug,
        string name,
        List<SourceRecord<SpeciesTraitFields>> sourceTraits,
        SpeciesComplement complement)
    {
        var sizes = ParseSizes(Single(sourceTraits, "SIZE", slug).Desc);
        var speed = ParseSpeed(Single(sourceTraits, "SPEED", slug).Desc);

        var traits = sourceTraits
            .Where(t => t.Fields.Type is null)
            .Select(t => new FeatureDefinition
            {
                Slug = SnapshotReader.ChildSlug(t.Pk, slug),
                Name = t.Fields.Name,
                Description = t.Fields.Desc,
                Effects = complement.Traits.GetValueOrDefault(SnapshotReader.ChildSlug(t.Pk, slug))?.Effects ?? [],
            })
            .ToList();

        // Un effet sur un trait qui n'existe pas (faute de frappe, trait renommé) serait perdu sans bruit.
        var unknownTraits = complement.Traits.Keys.Except(traits.Select(t => t.Slug)).ToList();
        if (unknownTraits.Count > 0)
        {
            throw new InvalidDataException($"species.json, {slug} : traits absents de la source : {string.Join(", ", unknownTraits)}.");
        }

        // La taille au choix (humain, tieffelin) vient de la source : l'importeur en fait le choix « size ».
        var choices = sizes.Count > 1
            ? [.. complement.Choices, new ChoiceDefinition
            {
                Key = "size",
                Kind = ChoiceKind.Size,
                Count = 1,
                Options = [.. sizes.Select(size => size.ToString().ToLowerInvariant())],
            }]
            : complement.Choices;

        return new SpeciesDefinition
        {
            Slug = slug,
            Name = name,
            Sizes = sizes,
            Speed = speed,
            Traits = traits,
            Choices = choices,
            Lineages = complement.Lineages,
            Spells = complement.Spells,
        };
    }

    private static SpeciesTraitFields Single(List<SourceRecord<SpeciesTraitFields>> traits, string type, string species) =>
        traits.SingleOrDefault(t => t.Fields.Type == type)?.Fields
            ?? throw new InvalidDataException($"SpeciesTrait.json : {species} n'a pas exactement un trait {type}.");

    /// <summary>« Medium (about 4–7 feet tall) or Small (about 2–4 feet tall), chosen… » → [Medium, Small].</summary>
    private static List<CreatureSize> ParseSizes(string text)
    {
        var sizes = SizePattern().Matches(text).Select(m => Enum.Parse<CreatureSize>(m.Value)).Distinct().ToList();
        return sizes.Count > 0 ? sizes : throw new InvalidDataException($"SpeciesTrait.json : taille illisible « {text} ».");
    }

    /// <summary>« 30 feet » → 30.</summary>
    private static int ParseSpeed(string text)
    {
        var match = SpeedPattern().Match(text.Trim());
        return match.Success
            ? int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture)
            : throw new InvalidDataException($"SpeciesTrait.json : vitesse illisible « {text} ».");
    }

    [GeneratedRegex(@"\b(Small|Medium)\b")]
    private static partial Regex SizePattern();

    [GeneratedRegex(@"^(\d+) feet$")]
    private static partial Regex SpeedPattern();

    private sealed record SpeciesComplement
    {
        /// <summary>Effets des traits, par slug de trait. Un trait absent d'ici est seulement affiché.</summary>
        public IReadOnlyDictionary<string, TraitComplement> Traits { get; init; } = new Dictionary<string, TraitComplement>();

        public IReadOnlyList<ChoiceDefinition> Choices { get; init; } = [];

        public IReadOnlyList<LineageDefinition> Lineages { get; init; } = [];

        public IReadOnlyList<GrantedSpell> Spells { get; init; } = [];
    }

    private sealed record TraitComplement
    {
        public required IReadOnlyList<EffectDefinition> Effects { get; init; }
    }
}
