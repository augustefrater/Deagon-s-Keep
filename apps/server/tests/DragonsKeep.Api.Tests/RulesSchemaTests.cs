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
        var version = await factory.CreateTestRulesetVersionAsync();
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
        var id = await factory.AddAsync(new SpeciesEntry { RulesetVersionId = version, Slug = "dwarf", Name = "Dwarf", Data = dwarf });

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
        var version = await factory.CreateTestRulesetVersionAsync();
        var defense = new FeatDefinition { Slug = "defense", Name = "Defense", Category = FeatCategory.FightingStyle };

        // La contrainte ck_feats_category n'accepte que « fightingStyle » : l'insertion échouerait
        // si le convertisseur écrivait « FightingStyle » ou « fighting-style ».
        var id = await factory.AddAsync(new FeatEntry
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
        var first = await factory.CreateTestRulesetVersionAsync();
        var second = await factory.CreateTestRulesetVersionAsync();
        await factory.AddAsync(Poisoned(first));

        // Même slug dans une autre version : permis, chaque version a son propre contenu.
        await factory.AddAsync(Poisoned(second));

        await Assert.ThrowsAsync<DbUpdateException>(() => factory.AddAsync(Poisoned(first)));
    }

    [Fact]
    public async Task DeletingVersion_DeletesItsContent()
    {
        var version = await factory.CreateTestRulesetVersionAsync();
        var id = await factory.AddAsync(Poisoned(version));

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.RulesetVersions.Where(v => v.Id == version).ExecuteDeleteAsync();

        Assert.False(await db.Conditions.AnyAsync(c => c.Id == id));
    }

    [Fact]
    public async Task DeletingVersion_UsedByCampaign_IsRefused()
    {
        var version = await factory.CreateTestRulesetVersionAsync();
        await factory.AddAsync(new Campaign { Name = "Test", RulesetVersionId = version });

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
            () => factory.AddAsync(new Campaign { Name = "Test", RulesetVersionId = Guid.CreateVersion7() }));
        Assert.Equal(Npgsql.PostgresErrorCodes.ForeignKeyViolation, Assert.IsType<Npgsql.PostgresException>(exception.InnerException).SqlState);
    }

    private static ConditionEntry Poisoned(Guid version) => new()
    {
        RulesetVersionId = version,
        Slug = "poisoned",
        Name = "Poisoned",
        Data = new ConditionDefinition { Slug = "poisoned", Name = "Poisoned", Description = "…" },
    };
}
