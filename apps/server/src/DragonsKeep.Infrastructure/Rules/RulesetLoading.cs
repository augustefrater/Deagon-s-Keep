using DragonsKeep.Rules.Characters;
using DragonsKeep.Rules.Definitions;
using Microsoft.EntityFrameworkCore;

namespace DragonsKeep.Infrastructure.Rules;

public static class RulesetLoading
{
    /// <summary>
    /// Toutes les définitions d'une version, pour le moteur : une requête par table, en lecture seule.
    /// Une version ne change jamais : l'appelant peut garder le résultat en cache.
    /// </summary>
    public static async Task<Ruleset> LoadRulesetAsync(this AppDbContext db, Guid versionId, CancellationToken cancellationToken = default)
    {
        // Séquentiel : un DbContext n'accepte qu'une requête à la fois.
        async Task<IReadOnlyDictionary<string, TDefinition>> LoadAsync<TEntry, TDefinition>(IQueryable<TEntry> table)
            where TEntry : RulesEntry<TDefinition>
            where TDefinition : RulesDefinition =>
            Ruleset.BySlug(await table.AsNoTracking()
                .Where(e => e.RulesetVersionId == versionId)
                .Select(e => e.Data)
                .ToListAsync(cancellationToken));

        return new Ruleset
        {
            Species = await LoadAsync<SpeciesEntry, SpeciesDefinition>(db.Species),
            Backgrounds = await LoadAsync<BackgroundEntry, BackgroundDefinition>(db.Backgrounds),
            Classes = await LoadAsync<ClassEntry, ClassDefinition>(db.Classes),
            Feats = await LoadAsync<FeatEntry, FeatDefinition>(db.Feats),
            Spells = await LoadAsync<SpellEntry, SpellDefinition>(db.Spells),
            Items = await LoadAsync<ItemEntry, ItemDefinition>(db.Items),
            Skills = await LoadAsync<SkillEntry, SkillDefinition>(db.Skills),
            Languages = await LoadAsync<LanguageEntry, LanguageDefinition>(db.Languages),
        };
    }
}
