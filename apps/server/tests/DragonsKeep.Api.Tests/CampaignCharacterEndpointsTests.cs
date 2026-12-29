using System.Net;
using System.Net.Http.Json;
using DragonsKeep.Api.Characters;
using DragonsKeep.Api.Tests.Infrastructure;
using DragonsKeep.Infrastructure.Characters;
using DragonsKeep.Rules;

namespace DragonsKeep.Api.Tests;

/// <summary>Rattacher son personnage à une campagne, et la fiche de groupe que voient tous les membres.</summary>
[Collection(ApiCollectionDefinition.Name)]
public sealed class CampaignCharacterEndpointsTests(ApiFactory factory)
{
    [Fact]
    public async Task Attach_ShowsTheCharacterToEveryMember()
    {
        var (gm, owner, otherPlayer, campaignId) = await CreatePartyAsync();
        var character = await owner.CreateReadyCharacterAsync("Aria");

        var response = await owner.AttachAsync(campaignId, character.Id);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var attached = await response.ReadCharacterAsync();
        Assert.Equal((campaignId, ""), (attached.CampaignId, attached.Notes));

        // La même fiche de groupe pour le MJ et pour chaque joueur : les valeurs de l'exemple de la doc.
        foreach (var member in new[] { gm, owner, otherPlayer })
        {
            var entry = Assert.Single(await ListAsync(member, campaignId));
            Assert.Equal((character.Id, "Aria", 1, "elf", "bard"), (entry.Id, entry.Name, entry.Level, entry.Species, entry.Class));
            Assert.Equal((owner.Id, "Test User"), (entry.OwnerId, entry.OwnerDisplayName));
            Assert.Equal((12, 12, 13), (entry.ArmorClass, entry.PassivePerception, entry.SpellSaveDc));
            Assert.Equal(new CampaignCharacterHitPoints(9, 9, 0), entry.HitPoints);
            Assert.Empty(entry.Conditions);
        }
    }

    [Fact]
    public async Task AttachedCharacter_IsReadByMembersWithoutItsNotes()
    {
        var (gm, owner, otherPlayer, campaignId) = await CreatePartyAsync();
        var character = await owner.CreateReadyCharacterAsync("Aria");
        var withNotes = await owner.Client.PatchAsJsonAsync($"/api/characters/{character.Id}", new { version = character.Version, notes = "Secretly a dragon." });
        withNotes.EnsureSuccessStatusCode();
        (await owner.AttachAsync(campaignId, character.Id)).EnsureSuccessStatusCode();

        foreach (var member in new[] { gm, otherPlayer })
        {
            var read = await member.GetCharacterAsync(character.Id);
            Assert.Equal(("Aria", campaignId), (read.Name, read.CampaignId));
            Assert.Null(read.Notes);
        }

        Assert.Equal("Secretly a dragon.", (await owner.GetCharacterAsync(character.Id)).Notes);
    }

    [Fact]
    public async Task Attach_SomeoneElsesOrAnUnknownCharacter_IsNotFound()
    {
        var (_, owner, otherPlayer, campaignId) = await CreatePartyAsync();
        var othersCharacter = await otherPlayer.CreateReadyCharacterAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await owner.AttachAsync(campaignId, othersCharacter.Id)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await owner.AttachAsync(campaignId, Guid.CreateVersion7())).StatusCode);
        Assert.Null((await otherPlayer.GetCharacterAsync(othersCharacter.Id)).CampaignId);
    }

    [Fact]
    public async Task Attach_ByTheGameMaster_IsForbidden()
    {
        var (gm, _, _, campaignId) = await CreatePartyAsync();
        var character = await gm.CreateReadyCharacterAsync();

        var response = await gm.AttachAsync(campaignId, character.Id);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Empty(await ListAsync(gm, campaignId));
    }

    [Fact]
    public async Task Attach_ConflictsWithTheCharacterOrTheCampaign()
    {
        var (gm, owner, _, campaignId) = await CreatePartyAsync();

        // Brouillon.
        var draft = await owner.CreateCharacterAsync();
        Assert.Equal(HttpStatusCode.Conflict, (await owner.AttachAsync(campaignId, draft.Id)).StatusCode);

        // Déjà dans une campagne : celle-ci, ou une autre où le joueur joue aussi.
        var attached = await owner.CreateReadyCharacterAsync("First");
        (await owner.AttachAsync(campaignId, attached.Id)).EnsureSuccessStatusCode();
        var otherCampaign = await gm.CreateCampaignAsync("Other");
        await gm.InvitePlayerAsync(otherCampaign.Id, owner);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.AttachAsync(campaignId, attached.Id)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.AttachAsync(otherCampaign.Id, attached.Id)).StatusCode);

        // Un second personnage du même joueur dans la même campagne : l'index unique.
        var second = await owner.CreateReadyCharacterAsync("Second");
        var response = await owner.AttachAsync(campaignId, second.Id);
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        // Une autre version des règles que celle de la campagne.
        var otherVersion = await factory.CreateTestRulesetVersionAsync();
        await factory.UpdateCharacterAsync(second.Id, c => c.RulesetVersionId = otherVersion);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.AttachAsync(otherCampaign.Id, second.Id)).StatusCode);

        Assert.Equal(["First"], (await ListAsync(gm, campaignId)).Select(c => c.Name));
        Assert.Empty(await ListAsync(gm, otherCampaign.Id));
    }

    [Fact]
    public async Task CampaignCharacters_AreHiddenFromNonMembers()
    {
        var (_, owner, _, campaignId) = await CreatePartyAsync();
        var character = await owner.CreateReadyCharacterAsync();
        (await owner.AttachAsync(campaignId, character.Id)).EnsureSuccessStatusCode();
        var stranger = await factory.CreateSignedInUserAsync();
        var strangersCharacter = await stranger.CreateReadyCharacterAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await stranger.Client.GetAsync($"/api/campaigns/{campaignId}/characters")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.AttachAsync(campaignId, strangersCharacter.Id)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.Client.GetAsync($"/api/characters/{character.Id}")).StatusCode);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Detach_ByTheOwnerOrTheGameMaster_GivesTheCharacterBack(bool byGameMaster)
    {
        var (gm, owner, _, campaignId) = await CreatePartyAsync();
        var character = await owner.CreateReadyCharacterAsync();
        (await owner.AttachAsync(campaignId, character.Id)).EnsureSuccessStatusCode();

        var response = await DetachAsync(byGameMaster ? gm : owner, campaignId, character.Id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await ListAsync(gm, campaignId));
        // Le personnage reste à son propriétaire, intact, et peut être rattaché à nouveau.
        var read = await owner.GetCharacterAsync(character.Id);
        Assert.Null(read.CampaignId);
        Assert.Equal(CharacterStatus.Ready, read.Status);
        Assert.Equal(HttpStatusCode.OK, (await owner.AttachAsync(campaignId, character.Id)).StatusCode);
    }

    [Fact]
    public async Task Detach_ByAnotherPlayer_IsForbidden()
    {
        var (gm, owner, otherPlayer, campaignId) = await CreatePartyAsync();
        var character = await owner.CreateReadyCharacterAsync();
        (await owner.AttachAsync(campaignId, character.Id)).EnsureSuccessStatusCode();

        var response = await DetachAsync(otherPlayer, campaignId, character.Id);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Single(await ListAsync(gm, campaignId));
    }

    [Fact]
    public async Task Detach_ACharacterNotInTheCampaign_IsNotFound()
    {
        var (gm, owner, _, campaignId) = await CreatePartyAsync();
        var notAttached = await owner.CreateReadyCharacterAsync("Not attached");
        var attached = await owner.CreateReadyCharacterAsync("Attached");
        (await owner.AttachAsync(campaignId, attached.Id)).EnsureSuccessStatusCode();
        var otherCampaign = await gm.CreateCampaignAsync("Other");
        var stranger = await factory.CreateSignedInUserAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await DetachAsync(owner, campaignId, notAttached.Id)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await DetachAsync(owner, campaignId, Guid.CreateVersion7())).StatusCode);
        // Le MJ d'une autre campagne, avec le bon personnage : il n'est pas dans la sienne.
        Assert.Equal(HttpStatusCode.NotFound, (await DetachAsync(gm, otherCampaign.Id, attached.Id)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await DetachAsync(stranger, campaignId, attached.Id)).StatusCode);
        Assert.Single(await ListAsync(gm, campaignId));
    }

    [Fact]
    public async Task DeletingTheCampaign_DetachesItsCharacters()
    {
        var (gm, owner, _, campaignId) = await CreatePartyAsync();
        var character = await owner.CreateReadyCharacterAsync();
        (await owner.AttachAsync(campaignId, character.Id)).EnsureSuccessStatusCode();

        (await gm.Client.DeleteAsync($"/api/campaigns/{campaignId}")).EnsureSuccessStatusCode();

        var read = await owner.GetCharacterAsync(character.Id);
        Assert.Null(read.CampaignId);
        Assert.Equal(CharacterStatus.Ready, read.Status);
        var summary = Assert.Single((await owner.Client.GetFromJsonAsync<List<CharacterSummary>>("/api/characters", RulesJson.Options))!);
        Assert.Null(summary.Campaign);
    }

    /// <summary>Une campagne sur la version courante, son MJ, et deux joueurs entrés par invitation.</summary>
    private async Task<(SignedInUser Gm, SignedInUser Owner, SignedInUser OtherPlayer, Guid CampaignId)> CreatePartyAsync()
    {
        await factory.ImportSrdAsync();
        var gm = await factory.CreateSignedInUserAsync();
        var owner = await factory.CreateSignedInUserAsync();
        var otherPlayer = await factory.CreateSignedInUserAsync();
        var campaign = await gm.CreateCampaignAsync();
        await gm.InvitePlayerAsync(campaign.Id, owner);
        await gm.InvitePlayerAsync(campaign.Id, otherPlayer);
        return (gm, owner, otherPlayer, campaign.Id);
    }

    private static Task<HttpResponseMessage> DetachAsync(SignedInUser user, Guid campaignId, Guid characterId) =>
        user.Client.DeleteAsync($"/api/campaigns/{campaignId}/characters/{characterId}");

    private static async Task<List<CampaignCharacter>> ListAsync(SignedInUser member, Guid campaignId)
    {
        var response = await member.Client.GetAsync($"/api/campaigns/{campaignId}/characters");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<List<CampaignCharacter>>(RulesJson.Options))!;
    }
}
