using System.Globalization;
using System.Text.RegularExpressions;
using DragonsKeep.Infrastructure.Rules;
using DragonsKeep.Rules.Definitions;
using DragonsKeep.SrdImport.Source;

namespace DragonsKeep.SrdImport.Content;

/// <summary>
/// Dons : nom, catégorie, prérequis, bénéfices et caractère répétable depuis la source ;
/// choix et effets des bénéfices depuis data/effects/feats.json.
/// </summary>
internal static partial class FeatImport
{
    public static List<FeatEntry> Read(SnapshotReader snapshot, string effectsDirectory, Guid rulesetVersionId)
    {
        var feats = snapshot.Read<FeatFields>("Feat.json");
        var benefits = snapshot.ReadChildren<FeatBenefitFields>("FeatBenefit.json", feats.Select(f => f.Pk));
        var complements = Complements.Read<FeatComplement>(
            effectsDirectory, "feats.json", feats.Select(f => SnapshotReader.Slug(f.Pk)));

        return [.. feats.Select(r =>
        {
            var slug = SnapshotReader.Slug(r.Pk);
            var feat = ToDefinition(slug, r.Fields, [.. benefits[r.Pk]], complements[slug]);
            return new FeatEntry { RulesetVersionId = rulesetVersionId, Slug = slug, Name = feat.Name, Category = feat.Category, Data = feat };
        })];
    }

    private static FeatDefinition ToDefinition(
        string slug,
        FeatFields source,
        List<SourceRecord<FeatBenefitFields>> sourceBenefits,
        FeatComplement complement)
    {
        var context = $"feats.json, {slug}";

        // Les clés des bénéfices de la source ne sont pas des slugs fiables (« alert_1_initative-proficiency »
        // pour deux bénéfices différents) : le slug vient du nom, ou du don pour un bénéfice sans nom.
        var benefits = sourceBenefits.Select(b =>
        {
            var benefitSlug = b.Fields.Name.Length > 0 ? Slugify(b.Fields.Name) : slug;
            var benefitComplement = complement.Benefits.GetValueOrDefault(benefitSlug) ?? new FeatureComplement();
            return new FeatureDefinition
            {
                Slug = benefitSlug,
                Name = b.Fields.Name.Length > 0 ? b.Fields.Name : source.Name,
                Description = b.Fields.Desc,
                Effects = benefitComplement.Effects,
                Spells = benefitComplement.Spells,
            };
        }).ToList();

        var duplicate = benefits.GroupBy(b => b.Slug).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
        {
            throw new InvalidDataException($"{context} : deux bénéfices ont le slug « {duplicate.Key} ».");
        }

        var unknown = complement.Benefits.Keys.Except(benefits.Select(b => b.Slug)).ToList();
        if (unknown.Count > 0)
        {
            throw new InvalidDataException($"{context} : bénéfices absents de la source : {string.Join(", ", unknown)}.");
        }

        return new FeatDefinition
        {
            Slug = slug,
            Name = source.Name,
            Category = source.Type switch
            {
                "Origin" => FeatCategory.Origin,
                "General" => FeatCategory.General,
                "Fighting Style" => FeatCategory.FightingStyle,
                "Epic Boon" => FeatCategory.EpicBoon,
                _ => throw new InvalidDataException($"{context} : catégorie inconnue « {source.Type} »."),
            },
            Prerequisite = ParsePrerequisite(source.Prerequisite, context),
            // La source marque un don répétable par un bénéfice « Repeatable » (gardé pour l'affichage).
            Repeatable = benefits.Any(b => b.Slug == "repeatable"),
            RepeatChoiceKey = complement.RepeatChoiceKey,
            Choices = complement.Choices,
            Benefits = benefits,
        };
    }

    /// <summary>
    /// « Level 4+, Strength or Dexterity 13+ » → niveau 4, Force ou Dextérité à 13. Chaque segment doit être
    /// reconnu : un prérequis nouveau dans la source fait échouer l'import au lieu d'être ignoré.
    /// </summary>
    private static FeatPrerequisite? ParsePrerequisite(string text, string context)
    {
        if (text.Length == 0)
        {
            return null;
        }

        var prerequisite = new FeatPrerequisite();
        foreach (var segment in text.Split(", "))
        {
            if (LevelPattern().Match(segment) is { Success: true } level)
            {
                prerequisite = prerequisite with { MinimumLevel = int.Parse(level.Groups[1].Value, CultureInfo.InvariantCulture) };
            }
            else if (AbilityPattern().Match(segment) is { Success: true } ability)
            {
                prerequisite = prerequisite with
                {
                    Abilities = [.. ability.Groups[1].Value.Split(" or ").Select(Enum.Parse<Ability>)],
                    AbilityMinimum = int.Parse(ability.Groups[2].Value, CultureInfo.InvariantCulture),
                };
            }
            else if (segment == "Spellcasting Feature")
            {
                prerequisite = prerequisite with { RequiresSpellcasting = true };
            }
            else if (segment == "Fighting Style Feature")
            {
                prerequisite = prerequisite with { RequiresFightingStyle = true };
            }
            else
            {
                throw new InvalidDataException($"{context} : prérequis illisible « {segment} ».");
            }
        }

        return prerequisite;
    }

    /// <summary>« Initiative Proficiency » → « initiative-proficiency ».</summary>
    private static string Slugify(string name) => NonSlugPattern().Replace(name.ToLowerInvariant(), "-").Trim('-');

    [GeneratedRegex(@"^Level (\d+)\+$")]
    private static partial Regex LevelPattern();

    [GeneratedRegex(@"^((?:Strength|Dexterity|Constitution|Intelligence|Wisdom|Charisma)(?: or (?:Strength|Dexterity|Constitution|Intelligence|Wisdom|Charisma))*) (\d+)\+$")]
    private static partial Regex AbilityPattern();

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonSlugPattern();

    private sealed record FeatComplement
    {
        public IReadOnlyList<ChoiceDefinition> Choices { get; init; } = [];

        public string? RepeatChoiceKey { get; init; }

        /// <summary>Effets et sorts des bénéfices, par slug de bénéfice.</summary>
        public IReadOnlyDictionary<string, FeatureComplement> Benefits { get; init; } = new Dictionary<string, FeatureComplement>();
    }
}
