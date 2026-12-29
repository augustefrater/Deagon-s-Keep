using System.Net;
using System.Net.Http.Json;
using System.Text;
using DragonsKeep.Api.Characters;
using DragonsKeep.Api.Tests.Infrastructure;
using DragonsKeep.Infrastructure.Characters;
using DragonsKeep.Rules;
using DragonsKeep.Rules.Characters;

namespace DragonsKeep.Api.Tests;

/// <summary>
/// PUT /api/characters/{id}/build et POST /api/characters/{id}/ability-rolls : le brouillon se construit étape par
/// étape, erreurs comprises, et les valeurs tirées par le serveur ne viennent jamais du client.
/// </summary>
[Collection(ApiCollectionDefinition.Name)]
public sealed class CharacterBuildEndpointsTests(ApiFactory factory)
{
    [Fact]
    public async Task PutBuild_SavesTheDraftEvenWithErrors()
    {
        var (owner, created) = await CreateDraftAsync();
        var incomplete = CharacterHelpers.ElfBard() with { Languages = [] };

        var first = await owner.PutBuildAsync(created.Id, incomplete, created.Version);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var saved = await first.ReadCharacterAsync();
        var error = Assert.Single(saved.Errors);
        Assert.Equal(("languages", CharacterErrorCodes.ChoiceMissing), (error.Path, error.Code));
        Assert.Equal("elf", (await owner.GetCharacterAsync(created.Id)).Build.Species);

        // Complété avec la nouvelle version : plus d'erreur, la fiche est celle de l'exemple.
        var second = await (await owner.PutBuildAsync(created.Id, CharacterHelpers.ElfBard(), saved.Version)).ReadCharacterAsync();

        Assert.Empty(second.Errors);
        Assert.Equal((1, 9, CharacterStatus.Draft), (second.Level, second.Sheet!.HitPoints.Max, second.Status));
        Assert.NotEqual(saved.Version, second.Version);
    }

    [Fact]
    public async Task PutBuild_IgnoresServerRolledValuesSentByTheClient()
    {
        var (owner, created) = await CreateDraftAsync();
        var bard = CharacterHelpers.ElfBard();
        var cheating = bard with
        {
            AbilityScores = bard.AbilityScores! with { Method = AbilityScoreMethod.Roll, Rolled = [18, 18, 18, 18, 18, 18] },
            Classes = [bard.Classes[0] with
            {
                Levels = [bard.Classes[0].Levels[0] with { HitPoints = new HitPointsBuild { Method = HitPointsMethod.Max, Value = 12 } }],
            }],
        };

        var saved = await (await owner.PutBuildAsync(created.Id, cheating, created.Version)).ReadCharacterAsync();

        Assert.Null(saved.Build.AbilityScores!.Rolled);
        Assert.Null(saved.Build.Classes[0].Levels[0].HitPoints.Value);
        Assert.Contains(saved.Errors, e => (e.Path, e.Code) == ("abilityScores.rolled", CharacterErrorCodes.ChoiceMissing));
    }

    [Fact]
    public async Task AbilityRolls_RollsSixScoresOnce_AndTheyAreNeverLost()
    {
        var (owner, created) = await CreateDraftAsync();
        var withRollMethod = await PutRollMethodAsync(owner, created);

        var response = await owner.Client.PostAsync($"/api/characters/{created.Id}/ability-rolls", content: null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var rolled = (await response.Content.ReadFromJsonAsync<AbilityRollsResponse>(RulesJson.Options))!.Rolled;
        Assert.Equal(6, rolled.Count);
        Assert.All(rolled, value => Assert.InRange(value, 3, 18));
        var read = await owner.GetCharacterAsync(created.Id);
        Assert.Equal(rolled, read.Build.AbilityScores!.Rolled);

        // Une seule fois.
        Assert.Equal(HttpStatusCode.Conflict, (await owner.Client.PostAsync($"/api/characters/{created.Id}/ability-rolls", content: null)).StatusCode);

        // Changer de méthode, puis retirer les caractéristiques, ne permet pas de tirer à nouveau.
        var pointBuy = await (await owner.PutBuildAsync(created.Id, CharacterHelpers.ElfBard(), read.Version)).ReadCharacterAsync();
        Assert.Equal(AbilityScoreMethod.PointBuy, pointBuy.Build.AbilityScores!.Method);
        Assert.Equal(rolled, pointBuy.Build.AbilityScores.Rolled);
        var removed = await (await owner.PutBuildAsync(created.Id, withRollMethod with { AbilityScores = null }, pointBuy.Version)).ReadCharacterAsync();
        Assert.Equal(AbilityScoreMethod.Roll, removed.Build.AbilityScores!.Method);
        Assert.Equal(rolled, removed.Build.AbilityScores.Rolled);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.Client.PostAsync($"/api/characters/{created.Id}/ability-rolls", content: null)).StatusCode);
    }

    [Fact]
    public async Task AbilityRolls_RequireTheRollMethod()
    {
        var (owner, created) = await CreateDraftAsync();
        var noScores = await owner.Client.PostAsync($"/api/characters/{created.Id}/ability-rolls", content: null);
        var withPointBuy = await owner.PutBuildAsync(created.Id, CharacterHelpers.ElfBard(), created.Version);
        withPointBuy.EnsureSuccessStatusCode();

        var pointBuy = await owner.Client.PostAsync($"/api/characters/{created.Id}/ability-rolls", content: null);

        Assert.Equal((HttpStatusCode.Conflict, HttpStatusCode.Conflict), (noScores.StatusCode, pointBuy.StatusCode));
    }

    [Fact]
    public async Task PutBuild_WithAStaleVersion_IsAConflict()
    {
        var (owner, created) = await CreateDraftAsync();
        (await owner.PutBuildAsync(created.Id, CharacterHelpers.ElfBard(), created.Version)).EnsureSuccessStatusCode();

        var response = await owner.PutBuildAsync(created.Id, new CharacterBuild { Species = "dwarf" }, created.Version);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("elf", (await owner.GetCharacterAsync(created.Id)).Build.Species);
    }

    [Fact]
    public async Task FinalizedCharacter_KeepsItsBuild()
    {
        var (owner, created) = await CreateDraftAsync();
        await factory.UpdateCharacterAsync(created.Id, c =>
        {
            c.Status = CharacterStatus.Ready;
            c.State = new CharacterState { Hp = new HitPointsState { Current = 9 } };
        });
        var version = (await owner.GetCharacterAsync(created.Id)).Version;

        var put = await owner.PutBuildAsync(created.Id, CharacterHelpers.ElfBard(), version);
        var rolls = await owner.Client.PostAsync($"/api/characters/{created.Id}/ability-rolls", content: null);

        Assert.Equal((HttpStatusCode.Conflict, HttpStatusCode.Conflict), (put.StatusCode, rolls.StatusCode));
        Assert.Null((await owner.GetCharacterAsync(created.Id)).Build.Species);
    }

    [Fact]
    public async Task PutBuild_AboveLevelOne_IsABadRequest()
    {
        var (owner, created) = await CreateDraftAsync();
        var bard = CharacterHelpers.ElfBard();
        var levelTwo = new ClassLevelBuild { Level = 2, HitPoints = new HitPointsBuild { Method = HitPointsMethod.Average } };
        var build = bard with { Classes = [bard.Classes[0] with { Levels = [.. bard.Classes[0].Levels, levelTwo] }] };

        var response = await owner.PutBuildAsync(created.Id, build, created.Version);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("""{ "build": { "schemaVersion": 1 } }""")]                           // version absente
    [InlineData("""{ "build": { "speices": "elf" }, "version": 1 }""")]               // faute de frappe dans le build
    [InlineData("""{ "build": { }, "version": 1, "status": "ready" }""")]             // champ inconnu de la requête
    public async Task PutBuild_RejectsAMalformedBody(string body)
    {
        var (owner, created) = await CreateDraftAsync();

        var response = await owner.Client.PutAsync($"/api/characters/{created.Id}/build", new StringContent(body, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task PutBuildAndAbilityRolls_AreForTheOwnerOnly()
    {
        var (owner, created) = await CreateDraftAsync();
        var gm = await factory.CreateSignedInUserAsync();
        var stranger = await factory.CreateSignedInUserAsync();
        var campaign = await gm.CreateCampaignAsync();
        await gm.InvitePlayerAsync(campaign.Id, owner);
        await factory.UpdateCharacterAsync(created.Id, c => c.CampaignId = campaign.Id);
        var version = (await owner.GetCharacterAsync(created.Id)).Version;

        foreach (var (user, expected) in new[] { (gm, HttpStatusCode.Forbidden), (stranger, HttpStatusCode.NotFound) })
        {
            Assert.Equal(expected, (await user.PutBuildAsync(created.Id, CharacterHelpers.ElfBard(), version)).StatusCode);
            Assert.Equal(expected, (await user.Client.PostAsync($"/api/characters/{created.Id}/ability-rolls", content: null)).StatusCode);
        }

        Assert.Null((await owner.GetCharacterAsync(created.Id)).Build.Species);
    }

    private async Task<(SignedInUser Owner, CharacterDetails Character)> CreateDraftAsync()
    {
        await factory.ImportSrdAsync();
        var owner = await factory.CreateSignedInUserAsync();
        return (owner, await owner.CreateCharacterAsync("Aria"));
    }

    /// <summary>L'exemple de la doc avec la méthode roll, avant tirage : renvoie le build envoyé.</summary>
    private static async Task<CharacterBuild> PutRollMethodAsync(SignedInUser owner, CharacterDetails created)
    {
        var build = CharacterHelpers.ElfBard() with { AbilityScores = new AbilityScoresBuild { Method = AbilityScoreMethod.Roll } };
        (await owner.PutBuildAsync(created.Id, build, created.Version)).EnsureSuccessStatusCode();
        return build;
    }
}
