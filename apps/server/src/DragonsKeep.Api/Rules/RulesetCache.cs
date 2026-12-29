using DragonsKeep.Infrastructure;
using DragonsKeep.Infrastructure.Rules;
using DragonsKeep.Rules.Characters;
using Microsoft.Extensions.Caching.Memory;

namespace DragonsKeep.Api.Rules;

/// <summary>
/// Les règles d'une version, chargées une fois puis gardées en mémoire : une version importée ne change jamais,
/// le cache n'a donc rien à invalider. Chaque évaluation de personnage en a besoin en entier (les options d'un
/// choix manquant parcourent tout le contenu), et la charger coûte une requête par table.
/// </summary>
public sealed class RulesetCache(IMemoryCache cache)
{
    // Une version qui ne sert plus (personnages migrés, anciens imports) finit par quitter la mémoire.
    private static readonly TimeSpan _slidingExpiration = TimeSpan.FromHours(1);

    public async Task<Ruleset> GetAsync(Guid versionId, AppDbContext db, CancellationToken cancellationToken)
    {
        // Deux requêtes simultanées sur une version absente la chargent chacune : sans conséquence, le résultat
        // est le même, et c'est plus simple qu'un verrou.
        var ruleset = await cache.GetOrCreateAsync(
            (typeof(RulesetCache), versionId),
            entry =>
            {
                entry.SlidingExpiration = _slidingExpiration;
                return db.LoadRulesetAsync(versionId, cancellationToken);
            });
        return ruleset!;
    }
}
