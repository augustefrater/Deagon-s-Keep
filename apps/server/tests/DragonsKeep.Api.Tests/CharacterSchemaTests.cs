using System.Text.Json;
using System.Text.Json.Nodes;
using DragonsKeep.Api.Tests.Infrastructure;
using DragonsKeep.Infrastructure;
using DragonsKeep.Infrastructure.Campaigns;
using DragonsKeep.Infrastructure.Characters;
using DragonsKeep.Rules;
using DragonsKeep.Rules.Characters;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace DragonsKeep.Api.Tests;

/// <summary>
/// La table campaign.characters sur un vrai PostgreSQL (migration AddCharacters) : documents jsonb relus à
/// l'identique, contraintes CHECK, suppressions en cascade ou détachement, index unique et version xmin.
/// </summary>
[Collection(ApiCollectionDefinition.Name)]
public sealed class CharacterSchemaTests(ApiFactory factory)
{
    [Fact]
    public async Task BuildAndState_RoundTripThroughJsonb()
    {
        var (owner, version) = await OwnerAndVersionAsync();
        var build = new CharacterBuild
        {
            Species = "elf",
            SpeciesChoices = new Dictionary<string, JsonElement>
            {
                ["lineage"] = JsonSerializer.SerializeToElement("high-elf"),
                ["skills"] = JsonSerializer.SerializeToElement<string[]>(["perception"]),
            },
            Languages = ["elvish", "dwarvish"],
        };
        var state = new CharacterState
        {
            Hp = new HitPointsState { Current = 9, Temporary = 2 },
            SpellSlotsUsed = new Dictionary<int, int> { [1] = 1 },
            Conditions = ["poisoned"],
        };
        var id = await factory.AddAsync(NewCharacter(owner, version, build: build, state: state));

        var stored = await FindAsync(id);

        // Les records comparent leurs listes et dictionnaires par référence : on compare donc le JSON réécrit.
        // Sans tenir compte de l'ordre des clés : jsonb les range par longueur puis par ordre alphabétique,
        // un dictionnaire de choix revient donc dans un autre ordre (« skills » avant « lineage »).
        AssertSameJson(build, stored.Build);
        AssertSameJson(state, stored.State);
        Assert.Equal((CharacterStatus.Ready, 1, ""), (stored.Status, stored.Level, stored.Notes));
    }

    [Fact]
    public async Task ReadyCharacter_WithoutState_IsRefused()
    {
        var (owner, version) = await OwnerAndVersionAsync();

        await AssertRefusedAsync(
            NewCharacter(owner, version, status: CharacterStatus.Ready),
            PostgresErrorCodes.CheckViolation,
            "ck_characters_ready_has_state");
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(5, -1)]
    public async Task NegativeHitPoints_AreRefused(int current, int temporary)
    {
        var (owner, version) = await OwnerAndVersionAsync();
        var state = new CharacterState { Hp = new HitPointsState { Current = current, Temporary = temporary } };

        await AssertRefusedAsync(
            NewCharacter(owner, version, state: state),
            PostgresErrorCodes.CheckViolation,
            "ck_characters_hit_points");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(21)]
    public async Task Level_OutsideOneToTwenty_IsRefused(int level)
    {
        var (owner, version) = await OwnerAndVersionAsync();

        await AssertRefusedAsync(NewCharacter(owner, version, level: level), PostgresErrorCodes.CheckViolation, "ck_characters_level");
    }

    [Fact]
    public async Task DeletingTheAccount_DeletesItsCharacters()
    {
        var owner = await factory.CreateSignedInUserAsync();
        var version = await factory.CreateTestRulesetVersionAsync();
        var id = await factory.AddAsync(NewCharacter(owner.Id, version));

        await owner.DeleteAccountAsync();

        Assert.Null(await FindOrNullAsync(id));
    }

    [Fact]
    public async Task DeletingTheCampaign_DetachesItsCharacters()
    {
        var (owner, version) = await OwnerAndVersionAsync();
        var campaign = await factory.AddAsync(new Campaign { Name = "Test", RulesetVersionId = version });
        var id = await factory.AddAsync(NewCharacter(owner, version, campaign: campaign));

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Campaigns.Where(c => c.Id == campaign).ExecuteDeleteAsync();
        }

        // Le joueur garde son personnage, qui n'est plus rattaché.
        Assert.Null((await FindAsync(id)).CampaignId);
    }

    [Fact]
    public async Task DeletingAVersion_UsedByACharacter_IsRefused()
    {
        var (owner, version) = await OwnerAndVersionAsync();
        await factory.AddAsync(NewCharacter(owner, version));

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var exception = await Assert.ThrowsAsync<PostgresException>(() => db.RulesetVersions.Where(v => v.Id == version).ExecuteDeleteAsync());
        Assert.Equal((PostgresErrorCodes.RestrictViolation, "fk_characters_ruleset_versions_ruleset_version_id"), (exception.SqlState, exception.ConstraintName));
    }

    [Fact]
    public async Task APlayer_HasAtMostOneCharacterPerCampaign()
    {
        var (owner, version) = await OwnerAndVersionAsync();
        var first = await factory.AddAsync(new Campaign { Name = "First", RulesetVersionId = version });
        var second = await factory.AddAsync(new Campaign { Name = "Second", RulesetVersionId = version });
        await factory.AddAsync(NewCharacter(owner, version, campaign: first));

        // Autant de personnages qu'il veut hors campagne, et un dans chaque campagne.
        await factory.AddAsync(NewCharacter(owner, version));
        await factory.AddAsync(NewCharacter(owner, version));
        await factory.AddAsync(NewCharacter(owner, version, campaign: second));

        await AssertRefusedAsync(
            NewCharacter(owner, version, campaign: first),
            PostgresErrorCodes.UniqueViolation,
            "ix_characters_one_per_player_and_campaign");
    }

    [Fact]
    public async Task Version_ChangesOnEachWrite_AndAStaleWriteFails()
    {
        var (owner, version) = await OwnerAndVersionAsync();
        var id = await factory.AddAsync(NewCharacter(owner, version));

        // Deux lecteurs lisent la même version ; le premier écrit, le second écrit ensuite sur une version périmée.
        await using var firstScope = factory.Services.CreateAsyncScope();
        await using var secondScope = factory.Services.CreateAsyncScope();
        var firstDb = firstScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var secondDb = secondScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var first = await firstDb.Characters.SingleAsync(c => c.Id == id);
        var second = await secondDb.Characters.SingleAsync(c => c.Id == id);
        var read = first.Version;

        first.Name = "First";
        await firstDb.SaveChangesAsync();
        second.Name = "Second";

        Assert.NotEqual(read, first.Version);
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => secondDb.SaveChangesAsync());
        Assert.Equal("First", (await FindAsync(id)).Name);
    }

    /// <summary>Un personnage minimal ; avec un état, il est prêt (sauf statut donné).</summary>
    private static Character NewCharacter(
        Guid owner,
        Guid version,
        CharacterStatus? status = null,
        CharacterBuild? build = null,
        CharacterState? state = null,
        Guid? campaign = null,
        int level = 1) => new()
        {
            OwnerId = owner,
            RulesetVersionId = version,
            CampaignId = campaign,
            Name = "Test",
            Status = status ?? (state is null ? CharacterStatus.Draft : CharacterStatus.Ready),
            Level = level,
            Build = build ?? new CharacterBuild(),
            State = state,
        };

    private async Task<(Guid Owner, Guid Version)> OwnerAndVersionAsync() =>
        ((await factory.CreateSignedInUserAsync()).Id, await factory.CreateTestRulesetVersionAsync());

    private async Task<Character> FindAsync(Guid id) =>
        await FindOrNullAsync(id) ?? throw new InvalidOperationException($"Character {id} not found.");

    private async Task<Character?> FindOrNullAsync(Guid id)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<AppDbContext>().Characters.AsNoTracking().SingleOrDefaultAsync(c => c.Id == id);
    }

    private static void AssertSameJson<T>(T expected, T actual)
    {
        var expectedJson = JsonSerializer.Serialize(expected, RulesJson.Options);
        var actualJson = JsonSerializer.Serialize(actual, RulesJson.Options);
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(expectedJson), JsonNode.Parse(actualJson)), $"Expected {expectedJson}, got {actualJson}.");
    }

    /// <summary>L'insertion échoue sur cette contrainte précise, pas sur une autre.</summary>
    private async Task AssertRefusedAsync(Character character, string sqlState, string constraint)
    {
        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => factory.AddAsync(character));
        var postgres = Assert.IsType<PostgresException>(exception.InnerException);
        Assert.Equal((sqlState, constraint), (postgres.SqlState, postgres.ConstraintName));
    }
}
