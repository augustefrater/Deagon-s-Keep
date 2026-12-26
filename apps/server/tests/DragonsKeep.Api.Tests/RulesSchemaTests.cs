using System.Text.Json;
using DragonsKeep.Api.Tests.Infrastructure;
using DragonsKeep.Infrastructure;
using DragonsKeep.Infrastructure.Campaigns;
using DragonsKeep.Infrastructure.Rules;
using DragonsKeep.Rules;
using DragonsKeep.Rules.Definitions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DragonsKeep.Api.Tests;

/// <summary>
/// Le schéma rules sur un vrai PostgreSQL : une définition relue depuis le jsonb est celle qui a été écrite,
/// et les contraintes des migrations AddRules et LinkCampaignsToRulesets tiennent.
/// </summary>
[Collection(ApiCollectionDefinition.Name)]
public sealed class RulesSchemaTests(ApiFactory factory)
{
    [Fact]
    public async Task Definition_RoundTripsThroughJsonb()
    {
        var version = await CreateVersionAsync();
        var dwarf = new SpeciesDefinition
        {
            Slug = "dwarf",
            Name = "Dwarf",
            Sizes = [CreatureSize.Medium],
            Speed = 30,
            Traits =
            [
                new FeatureDefinition
                {
                    Slug = "dwarven-toughness",
                    Name = "Dwarven Toughness",
                    Description = "…",
                    // Un effet proficiency : jsonb range les clés par longueur puis par ordre alphabétique,
                    // « type » se retrouve après « kind » et « slug ». C'est le cas que la relecture doit tenir.
                    Effects =
                    [
                        new ModifierEffect { Target = ModifierTarget.HitPointsPerLevel, Value = 1 },
                        new ProficiencyEffect { Kind = ProficiencyKind.Tool, Slug = "smiths-tools" },
                    ],
                },
            ],
        };
        var id = await AddAsync(new SpeciesEntry { RulesetVersionId = version, Slug = "dwarf", Name = "Dwarf", Data = dwarf });

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var stored = await db.Species.AsNoTracking().SingleAsync(s => s.Id == id);
        // Requête scalaire d'EF : la colonne doit s'appeler exactement « Value » (entre guillemets pour PostgreSQL).
        var rawJson = await db.Database
            .SqlQuery<string>($"""SELECT data::text AS "Value" FROM rules.species WHERE id = {id}""")
            .SingleAsync();

        // Les records comparent leurs listes par référence : on compare donc le JSON réécrit.
        Assert.Equal(
            JsonSerializer.Serialize(dwarf, RulesJson.Options),
            JsonSerializer.Serialize(stored.Data, RulesJson.Options));
        Assert.Contains("""{"kind": "tool", "slug": "smiths-tools", "type": "proficiency"}""", rawJson, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Feat_IsStoredWithTheApiSpellingOfItsCategory()
    {
        var version = await CreateVersionAsync();
        var defense = new FeatDefinition { Slug = "defense", Name = "Defense", Category = FeatCategory.FightingStyle };

        // La contrainte ck_feats_category n'accepte que « fightingStyle » : l'insertion échouerait
        // si le convertisseur écrivait « FightingStyle » ou « fighting-style ».
        var id = await AddAsync(new FeatEntry
        {
            RulesetVersionId = version,
            Slug = "defense",
            Name = "Defense",
            Category = FeatCategory.FightingStyle,
            Data = defense,
        });

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var fightingStyles = await db.Feats
            .Where(f => f.RulesetVersionId == version && f.Category == FeatCategory.FightingStyle)
            .Select(f => f.Id)
            .ToListAsync();
        Assert.Equal([id], fightingStyles);
    }

    [Fact]
    public async Task Slug_IsUniquePerVersionOnly()
    {
        var first = await CreateVersionAsync();
        var second = await CreateVersionAsync();
        await AddAsync(Poisoned(first));

        // Même slug dans une autre version : permis, chaque version a son propre contenu.
        await AddAsync(Poisoned(second));

        await Assert.ThrowsAsync<DbUpdateException>(() => AddAsync(Poisoned(first)));
    }

    [Fact]
    public async Task DeletingVersion_DeletesItsContent()
    {
        var version = await CreateVersionAsync();
        var id = await AddAsync(Poisoned(version));

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.RulesetVersions.Where(v => v.Id == version).ExecuteDeleteAsync();

        Assert.False(await db.Conditions.AnyAsync(c => c.Id == id));
    }

    [Fact]
    public async Task DeletingVersion_UsedByCampaign_IsRefused()
    {
        var version = await CreateVersionAsync();
        await AddAsync(new Campaign { Name = "Test", RulesetVersionId = version });

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var exception = await Assert.ThrowsAsync<Npgsql.PostgresException>(
            () => db.RulesetVersions.Where(v => v.Id == version).ExecuteDeleteAsync());
        // ON DELETE RESTRICT lève restrict_violation (23001), et non foreign_key_violation (23503, NO ACTION).
        Assert.Equal(Npgsql.PostgresErrorCodes.RestrictViolation, exception.SqlState);
    }

    [Fact]
    public async Task Campaign_WithUnknownVersion_IsRefused()
    {
        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => AddAsync(new Campaign { Name = "Test", RulesetVersionId = Guid.CreateVersion7() }));
        Assert.Equal(Npgsql.PostgresErrorCodes.ForeignKeyViolation, Assert.IsType<Npgsql.PostgresException>(exception.InnerException).SqlState);
    }

    private static ConditionEntry Poisoned(Guid version) => new()
    {
        RulesetVersionId = version,
        Slug = "poisoned",
        Name = "Poisoned",
        Data = new ConditionDefinition { Slug = "poisoned", Name = "Poisoned", Description = "…" },
    };

    /// <summary>
    /// Version de test, datée de 1970 : la version courante est la plus récente, ces versions ne le
    /// deviennent donc jamais pour les autres tests qui partagent la base.
    /// </summary>
    private async Task<Guid> CreateVersionAsync()
    {
        var version = new RulesetVersion
        {
            Source = "test",
            Snapshot = "test",
            Checksum = Guid.NewGuid().ToString("N"),
            Attribution = "test",
            ImportedAt = DateTimeOffset.UnixEpoch,
        };
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.RulesetVersions.Add(version);
        await db.SaveChangesAsync();
        return version.Id;
    }

    private async Task<Guid> AddAsync<TEntry>(TEntry entry)
        where TEntry : class
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Add(entry);
        await db.SaveChangesAsync();
        return db.Entry(entry).Property<Guid>("Id").CurrentValue;
    }
}
