using System.Globalization;
using DragonsKeep.Infrastructure.Rules;
using DragonsKeep.Rules.Definitions;
using DragonsKeep.SrdImport.Source;

namespace DragonsKeep.SrdImport.Content;

/// <summary>États, compétences et langues : de courtes listes de référence.</summary>
internal static class ReferenceImport
{
    public static List<ConditionEntry> ReadConditions(SnapshotReader snapshot, Guid rulesetVersionId) =>
        [.. snapshot.Read<DescriptionFields>("ConditionDescription.json").Select(r =>
        {
            var slug = SnapshotReader.Slug(r.Pk);
            // La source ne donne que le slug, d'un seul mot pour les 15 états (« blinded » → « Blinded »).
            var name = CultureInfo.InvariantCulture.TextInfo.ToTitleCase(slug);
            return new ConditionEntry
            {
                RulesetVersionId = rulesetVersionId,
                Slug = slug,
                Name = name,
                Data = new ConditionDefinition { Slug = slug, Name = name, Description = r.Fields.Desc },
            };
        })];

    /// <summary>
    /// La source ne donne ni la caractéristique d'une compétence ni son nom (« sleight-of-hand ») :
    /// ils viennent de data/effects/skills.json, recopiés de la table « Skills » du SRD 5.2.1.
    /// </summary>
    public static List<SkillEntry> ReadSkills(SnapshotReader snapshot, string effectsDirectory, Guid rulesetVersionId)
    {
        var source = snapshot.Read<DescriptionFields>("SkillDescription.json")
            .ToDictionary(r => SnapshotReader.Slug(r.Pk), r => r.Fields.Desc);
        var complements = Complements.Read<SkillComplement>(effectsDirectory, "skills.json", source.Keys);

        return [.. source.Select(skill =>
        {
            var complement = complements[skill.Key];
            return new SkillEntry
            {
                RulesetVersionId = rulesetVersionId,
                Slug = skill.Key,
                Name = complement.Name,
                Data = new SkillDefinition
                {
                    Slug = skill.Key,
                    Name = complement.Name,
                    Ability = complement.Ability,
                    Description = skill.Value,
                },
            };
        })];
    }

    /// <summary>
    /// Les langues ne sont qu'un tableau dans le texte du SRD (« Standard Languages », « Rare Languages ») :
    /// elles viennent entièrement de data/effects/languages.json.
    /// </summary>
    public static List<LanguageEntry> ReadLanguages(string effectsDirectory, Guid rulesetVersionId) =>
        [.. Complements.Read<LanguageComplement>(effectsDirectory, "languages.json").Select(language => new LanguageEntry
        {
            RulesetVersionId = rulesetVersionId,
            Slug = language.Key,
            Name = language.Value.Name,
            Data = new LanguageDefinition { Slug = language.Key, Name = language.Value.Name, Standard = language.Value.Standard },
        })];

    private sealed record LanguageComplement
    {
        public required string Name { get; init; }

        public required bool Standard { get; init; }
    }

    private sealed record SkillComplement
    {
        public required string Name { get; init; }

        public required Ability Ability { get; init; }
    }
}
