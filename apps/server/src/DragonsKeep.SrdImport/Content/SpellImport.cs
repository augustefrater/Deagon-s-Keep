using DragonsKeep.Infrastructure.Rules;
using DragonsKeep.Rules.Definitions;
using DragonsKeep.SrdImport.Source;

namespace DragonsKeep.SrdImport.Content;

/// <summary>Sorts : tout vient de Spell.json, sans complément.</summary>
internal static class SpellImport
{
    public static List<SpellEntry> Read(SnapshotReader snapshot, Guid rulesetVersionId) =>
        [.. snapshot.Read<SpellFields>("Spell.json").Select(r => ToEntry(rulesetVersionId, SnapshotReader.Slug(r.Pk), r.Fields))];

    private static SpellEntry ToEntry(Guid rulesetVersionId, string slug, SpellFields source)
    {
        var classes = source.Classes.Select(SnapshotReader.Slug).ToList();
        var spell = new SpellDefinition
        {
            Slug = slug,
            Name = source.Name,
            Level = source.Level,
            School = source.School,
            Classes = classes,
            CastingTime = CastingTime(source),
            Range = source.RangeText,
            Duration = source.Duration,
            Concentration = source.Concentration,
            Ritual = source.Ritual,
            Components = Components(source),
            Description = source.Desc,
            HigherLevels = string.IsNullOrWhiteSpace(source.HigherLevel) ? null : source.HigherLevel,
        };

        return new SpellEntry
        {
            RulesetVersionId = rulesetVersionId,
            Slug = slug,
            Name = source.Name,
            Data = spell,
            // Un niveau hors de 0..9 est refusé par la contrainte ck_spells_level.
            Level = (short)source.Level,
            School = source.School,
            ClassSlugs = classes,
        };
    }

    // La source donne un code (« bonus-action ») ; la fiche affiche le libellé du SRD (« Bonus Action »).
    // Un code inconnu fait échouer l'import plutôt que d'afficher un texte brut.
    private static string CastingTime(SpellFields source) => source.CastingTime switch
    {
        "action" => "Action",
        "bonus-action" => "Bonus Action",
        "reaction" when source.ReactionCondition is { Length: > 0 } condition => $"Reaction, {condition}",
        "reaction" => "Reaction",
        "1minute" => "1 minute",
        "10minutes" => "10 minutes",
        "1hour" => "1 hour",
        _ => throw new InvalidDataException($"Spell.json : temps d'incantation inconnu « {source.CastingTime} » ({source.Name})."),
    };

    /// <summary>« V, S, M (powdered rhubarb leaf) », comme dans le SRD.</summary>
    private static string Components(SpellFields source)
    {
        var components = new List<string>(3);
        if (source.Verbal)
        {
            components.Add("V");
        }

        if (source.Somatic)
        {
            components.Add("S");
        }

        if (source.Material)
        {
            components.Add(source.MaterialSpecified is { Length: > 0 } material ? $"M ({material})" : "M");
        }

        return string.Join(", ", components);
    }
}
