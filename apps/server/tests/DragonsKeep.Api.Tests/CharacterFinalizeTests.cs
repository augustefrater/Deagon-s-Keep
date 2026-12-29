using System.Net;
using System.Net.Http.Json;
using DragonsKeep.Api.Characters;
using DragonsKeep.Api.Tests.Infrastructure;
using DragonsKeep.Infrastructure.Characters;
using DragonsKeep.Rules;
using DragonsKeep.Rules.Characters;
using DragonsKeep.Rules.Definitions;
using Microsoft.AspNetCore.Mvc;

namespace DragonsKeep.Api.Tests;

/// <summary>POST /api/characters/{id}/finalize, et le parcours complet de création d'un personnage.</summary>
[Collection(ApiCollectionDefinition.Name)]
public sealed class CharacterFinalizeTests(ApiFactory factory)
{
    [Fact]
    public async Task Finalize_WithErrors_IsABadRequest_AndKeepsTheDraft()
    {
        var (owner, created) = await CreateDraftAsync();
        (await owner.PutBuildAsync(created.Id, CharacterHelpers.ElfBard() with { Languages = [] }, created.Version)).EnsureSuccessStatusCode();

        var response = await FinalizeAsync(owner, created.Id);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Equal(["languages"], problem!.Errors.Keys);
        var read = await owner.GetCharacterAsync(created.Id);
        Assert.Equal(CharacterStatus.Draft, read.Status);
        Assert.Null(read.State);
    }

    [Fact]
    public async Task Finalize_GivesTheInitialState_Once()
    {
        var (owner, created) = await CreateDraftAsync();
        var draft = await (await owner.PutBuildAsync(created.Id, CharacterHelpers.ElfBard(), created.Version)).ReadCharacterAsync();

        var response = await FinalizeAsync(owner, created.Id);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var ready = await response.ReadCharacterAsync();
        Assert.Equal((CharacterStatus.Ready, 1), (ready.Status, ready.Level));
        Assert.NotEqual(draft.Version, ready.Version);
        // PV au max, rien de dépensé, aucun état, inventaire vide, argent à 0.
        var state = ready.State!;
        Assert.Equal((9, 0, 0), (state.Hp.Current, state.Hp.Temporary, state.HitPointDiceUsed));
        Assert.Empty(state.SpellSlotsUsed);
        Assert.Empty(state.Conditions);
        Assert.Empty(state.Inventory);
        Assert.Equal(new Money(), state.Money);
        // La fiche lit désormais l'état.
        Assert.Equal((9, 9, 0), (ready.Sheet!.HitPoints.Max, ready.Sheet.HitPoints.Current, ready.Sheet.HitPoints.Temporary));

        var again = await FinalizeAsync(owner, created.Id);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
    }

    [Fact]
    public async Task Finalize_IsForTheOwnerOnly()
    {
        var (owner, created) = await CreateDraftAsync();
        (await owner.PutBuildAsync(created.Id, CharacterHelpers.ElfBard(), created.Version)).EnsureSuccessStatusCode();
        var gm = await factory.CreateSignedInUserAsync();
        var stranger = await factory.CreateSignedInUserAsync();
        var campaign = await gm.CreateCampaignAsync();
        await gm.InvitePlayerAsync(campaign.Id, owner);
        await factory.UpdateCharacterAsync(created.Id, c => c.CampaignId = campaign.Id);

        Assert.Equal(HttpStatusCode.Forbidden, (await FinalizeAsync(gm, created.Id)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await FinalizeAsync(stranger, created.Id)).StatusCode);
        Assert.Equal(CharacterStatus.Draft, (await owner.GetCharacterAsync(created.Id)).Status);
    }

    [Fact]
    public async Task FullJourney_FromAnEmptyDraftToAReadyCharacter()
    {
        await factory.ImportSrdAsync();
        var owner = await factory.CreateSignedInUserAsync();

        // 1. Un brouillon vide : la première chose à choisir est l'espèce.
        var character = await owner.CreateCharacterAsync("Aria");
        Assert.Equal("species", character.Errors[0].Path);

        // 2. Le build de l'exemple, avec des caractéristiques à tirer : il manque les valeurs tirées.
        var build = CharacterHelpers.ElfBard() with { AbilityScores = new AbilityScoresBuild { Method = AbilityScoreMethod.Roll } };
        character = await (await owner.PutBuildAsync(character.Id, build, character.Version)).ReadCharacterAsync();
        Assert.Contains(character.Errors, e => e.Path == "abilityScores.base");

        // 3. Le serveur tire les valeurs, le joueur les répartit dans l'ordre des caractéristiques.
        var rolls = await owner.Client.PostAsync($"/api/characters/{character.Id}/ability-rolls", content: null);
        var rolled = (await rolls.Content.ReadFromJsonAsync<AbilityRollsResponse>(RulesJson.Options))!.Rolled;
        var version = (await owner.GetCharacterAsync(character.Id)).Version;
        var assigned = build with
        {
            AbilityScores = build.AbilityScores! with { Base = Enum.GetValues<Ability>().Zip(rolled).ToDictionary(pair => pair.First, pair => pair.Second) },
        };
        character = await (await owner.PutBuildAsync(character.Id, assigned, version)).ReadCharacterAsync();
        Assert.Empty(character.Errors);

        // 4. Finalisé : prêt, avec ses PV au max, quels que soient les dés.
        var finalize = await FinalizeAsync(owner, character.Id);
        Assert.Equal(HttpStatusCode.OK, finalize.StatusCode);
        character = await finalize.ReadCharacterAsync();
        Assert.Equal(CharacterStatus.Ready, character.Status);
        Assert.Equal(character.Sheet!.HitPoints.Max, character.State!.Hp.Current);
        Assert.Equal(rolled, character.Build.AbilityScores!.Rolled);

        // 5. Le build est désormais figé, et la liste montre le personnage prêt.
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PutBuildAsync(character.Id, assigned, character.Version)).StatusCode);
        var summary = Assert.Single((await owner.Client.GetFromJsonAsync<List<CharacterSummary>>("/api/characters", RulesJson.Options))!);
        Assert.Equal((CharacterStatus.Ready, "elf", "bard"), (summary.Status, summary.Species, summary.Class));
    }

    private async Task<(SignedInUser Owner, CharacterDetails Character)> CreateDraftAsync()
    {
        await factory.ImportSrdAsync();
        var owner = await factory.CreateSignedInUserAsync();
        return (owner, await owner.CreateCharacterAsync("Aria"));
    }

    private static Task<HttpResponseMessage> FinalizeAsync(SignedInUser user, Guid characterId) =>
        user.Client.PostAsync($"/api/characters/{characterId}/finalize", content: null);
}
