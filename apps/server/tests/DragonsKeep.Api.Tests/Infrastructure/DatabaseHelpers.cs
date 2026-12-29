using DragonsKeep.Infrastructure;
using DragonsKeep.Infrastructure.Rules;
using Microsoft.Extensions.DependencyInjection;

namespace DragonsKeep.Api.Tests.Infrastructure;

/// <summary>Écritures directes en base, pour les tests de schéma qui vérifient les contraintes sans passer par l'API.</summary>
internal static class DatabaseHelpers
{
    /// <summary>
    /// Version de test, datée de 1970 : la version courante est la plus récente, ces versions ne le
    /// deviennent donc jamais pour les autres tests qui partagent la base.
    /// </summary>
    public static async Task<Guid> CreateTestRulesetVersionAsync(this ApiFactory factory)
    {
        var version = new RulesetVersion
        {
            Source = "test",
            Snapshot = "test",
            Checksum = Guid.NewGuid().ToString("N"),
            Attribution = "test",
            ImportedAt = DateTimeOffset.UnixEpoch,
        };
        return await factory.AddAsync(version);
    }

    /// <summary>Ajoute une entité dans son propre contexte et renvoie son Id.</summary>
    public static async Task<Guid> AddAsync<TEntity>(this ApiFactory factory, TEntity entity)
        where TEntity : class
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Add(entity);
        await db.SaveChangesAsync();
        return db.Entry(entity).Property<Guid>("Id").CurrentValue;
    }
}
