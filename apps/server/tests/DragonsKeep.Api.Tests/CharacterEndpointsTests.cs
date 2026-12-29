using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using DragonsKeep.Api.Authorization;
using DragonsKeep.Api.Characters;
using DragonsKeep.Api.Tests.Infrastructure;
using DragonsKeep.Infrastructure;
using DragonsKeep.Infrastructure.Characters;
using DragonsKeep.Infrastructure.Rules;
using DragonsKeep.Rules;
using DragonsKeep.Rules.Characters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DragonsKeep.Api.Tests;

/// <summary>
/// Création, liste et lecture des personnages, et qui peut les voir. Le rattachement à une campagne n'a pas encore
/// de route (étape 4D) : les tests le posent directement en base.
/// </summary>
[Collection(ApiCollectionDefinition.Name)]
public sealed class CharacterEndpointsTests(ApiFactory factory)
{
    [Theory]
    [InlineData("POST", "/api/characters")]
    [InlineData("GET", "/api/characters")]
    [InlineData("GET", "/api/characters/0195f4a0-0000-7000-8000-000000000000")]
    public async Task Routes_RequireSignedInUser(string method, string url)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), url) { Content = JsonContent.Create(new { name = "Aria" }) };

        var response = await factory.CreateClient().SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Create_GivesAnEmptyDraftOnTheCurrentRuleset()
    {
        await factory.ImportSrdAsync();
        var owner = await factory.CreateSignedInUserAsync();

        var response = await owner.Client.PostAsJsonAsync("/api/characters", new { name = "  Aria  " });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var character = await response.ReadCharacterAsync();
        Assert.Equal($"/api/characters/{character.Id}", response.Headers.Location?.OriginalString);
        Assert.Equal(("Aria", CharacterStatus.Draft, 1, owner.Id), (character.Name, character.Status, character.Level, character.OwnerId));
        Assert.Null(character.CampaignId);
        Assert.NotEqual(0u, character.Version);
        Assert.Equal("", character.Notes);

        // Build vide : pas encore de fiche, et la première chose à choisir est l'espèce.
        Assert.Null(character.Build.Species);
        Assert.Empty(character.Build.Classes);
        Assert.Null(character.State);
        Assert.Null(character.Sheet);
        var species = character.Errors[0];
        Assert.Equal(("species", CharacterErrorCodes.ChoiceMissing), (species.Path, species.Code));
        Assert.Contains("elf", species.Options!);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var versionId = await db.Characters.Where(c => c.Id == character.Id).Select(c => c.RulesetVersionId).SingleAsync();
        Assert.Equal(await db.RulesetVersions.CurrentIdAsync(), versionId);
    }

    [Theory]
    [InlineData("", 1)]
    [InlineData("   ", 1)]
    [InlineData("a", Character.NameMaxLength + 1)]
    public async Task Create_RejectsAnInvalidName(string part, int repeat)
    {
        var owner = await factory.CreateSignedInUserAsync();

        var response = await owner.Client.PostAsJsonAsync("/api/characters", new { name = string.Concat(Enumerable.Repeat(part, repeat)) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("name", problem!.Errors.Keys);
    }

    [Fact]
    public async Task List_GivesOnlyMyCharacters_MostRecentlyUpdatedFirst()
    {
        await factory.ImportSrdAsync();
        var owner = await factory.CreateSignedInUserAsync();
        var other = await factory.CreateSignedInUserAsync();
        var first = await owner.CreateCharacterAsync("First");
        await owner.CreateCharacterAsync("Second");
        await other.CreateCharacterAsync("Not mine");

        Assert.Equal(["Second", "First"], await ListNamesAsync(owner));

        // Modifier le premier le fait remonter en tête.
        await factory.UpdateCharacterAsync(first.Id, c => c.Name = "First, renamed");
        Assert.Equal(["First, renamed", "Second"], await ListNamesAsync(owner));
    }

    [Fact]
    public async Task List_ShowsSpeciesClassAndCampaign()
    {
        await factory.ImportSrdAsync();
        var gm = await factory.CreateSignedInUserAsync();
        var owner = await factory.CreateSignedInUserAsync();
        var campaign = await gm.CreateCampaignAsync("The Sunken Keep");
        await gm.InvitePlayerAsync(campaign.Id, owner);
        var character = await owner.CreateCharacterAsync();
        await factory.UpdateCharacterAsync(character.Id, c =>
        {
            c.Build = ElfBard();
            c.CampaignId = campaign.Id;
        });

        var summary = Assert.Single((await owner.Client.GetFromJsonAsync<List<CharacterSummary>>("/api/characters", RulesJson.Options))!);

        Assert.Equal((character.Id, CharacterStatus.Draft, 1), (summary.Id, summary.Status, summary.Level));
        Assert.Equal(("elf", "bard"), (summary.Species, summary.Class));
        Assert.Equal(new CharacterCampaign(campaign.Id, "The Sunken Keep"), summary.Campaign);
    }

    [Fact]
    public async Task Get_GivesTheOwnerTheSheetAndTheNotes()
    {
        await factory.ImportSrdAsync();
        var owner = await factory.CreateSignedInUserAsync();
        var created = await owner.CreateCharacterAsync("Aria");
        await factory.UpdateCharacterAsync(created.Id, c =>
        {
            c.Build = ElfBard();
            c.Notes = "Owes a favour to the temple.";
        });

        var character = await GetAsync(owner, created.Id);

        Assert.Equal("Owes a favour to the temple.", character.Notes);
        Assert.Empty(character.Errors);
        Assert.Equal((9, 12), (character.Sheet!.HitPoints.Max, character.Sheet.ArmorClass));
        // L'écriture a changé xmin : la version renvoyée est la nouvelle.
        Assert.NotEqual(created.Version, character.Version);
    }

    [Fact]
    public async Task Get_ShowsCampaignMembersTheCharacterWithoutNotes()
    {
        await factory.ImportSrdAsync();
        var gm = await factory.CreateSignedInUserAsync();
        var owner = await factory.CreateSignedInUserAsync();
        var otherPlayer = await factory.CreateSignedInUserAsync();
        var campaign = await gm.CreateCampaignAsync();
        await gm.InvitePlayerAsync(campaign.Id, owner);
        await gm.InvitePlayerAsync(campaign.Id, otherPlayer);
        var created = await owner.CreateCharacterAsync("Aria");
        await factory.UpdateCharacterAsync(created.Id, c =>
        {
            c.Build = ElfBard();
            c.CampaignId = campaign.Id;
            c.Notes = "Secretly a dragon.";
        });

        foreach (var viewer in new[] { gm, otherPlayer })
        {
            var character = await GetAsync(viewer, created.Id);

            Assert.Equal(("Aria", campaign.Id), (character.Name, character.CampaignId));
            Assert.Null(character.Notes);
            Assert.NotNull(character.Sheet);
        }
    }

    [Fact]
    public async Task Get_IsHiddenFromEveryoneElse()
    {
        await factory.ImportSrdAsync();
        var gm = await factory.CreateSignedInUserAsync();
        var owner = await factory.CreateSignedInUserAsync();
        var stranger = await factory.CreateSignedInUserAsync();
        var campaign = await gm.CreateCampaignAsync();
        await gm.InvitePlayerAsync(campaign.Id, owner);
        var outsideAnyCampaign = await owner.CreateCharacterAsync();
        var inCampaign = await owner.CreateCharacterAsync();
        await factory.UpdateCharacterAsync(inCampaign.Id, c => c.CampaignId = campaign.Id);

        // Même réponse qu'un personnage inexistant : on n'apprend pas qu'il existe.
        foreach (var (viewer, id) in new[] { (stranger, outsideAnyCampaign.Id), (stranger, inCampaign.Id), (gm, outsideAnyCampaign.Id), (owner, Guid.CreateVersion7()) })
        {
            var response = await viewer.Client.GetAsync($"/api/characters/{id}");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        }
    }

    [Fact]
    public async Task Policies_WithCharacterIdAsResource_GiveEachAccessItsRights()
    {
        // Chemin des futurs hubs SignalR, et des politiques Play et Own que les routes suivantes utiliseront.
        await factory.ImportSrdAsync();
        var gm = await factory.CreateSignedInUserAsync();
        var owner = await factory.CreateSignedInUserAsync();
        var otherPlayer = await factory.CreateSignedInUserAsync();
        var stranger = await factory.CreateSignedInUserAsync();
        var campaign = await gm.CreateCampaignAsync();
        await gm.InvitePlayerAsync(campaign.Id, owner);
        await gm.InvitePlayerAsync(campaign.Id, otherPlayer);
        var character = await owner.CreateCharacterAsync();
        await factory.UpdateCharacterAsync(character.Id, c => c.CampaignId = campaign.Id);

        using var scope = factory.Services.CreateScope();
        var authorization = scope.ServiceProvider.GetRequiredService<IAuthorizationService>();
        async Task<string> OutcomeAsync(SignedInUser user, string policy)
        {
            var result = await authorization.AuthorizeAsync(PrincipalOf(user), character.Id, policy);
            return result.Succeeded ? "allowed"
                : result.Failure!.FailureReasons.Any(reason => reason is NotFoundFailureReason) ? "hidden"
                : "forbidden";
        }

        // Dans l'ordre View, Play, Own.
        async Task<string[]> OutcomesAsync(SignedInUser user) =>
        [
            await OutcomeAsync(user, CharacterPolicies.View),
            await OutcomeAsync(user, CharacterPolicies.Play),
            await OutcomeAsync(user, CharacterPolicies.Own),
        ];

        Assert.Equal(["allowed", "allowed", "allowed"], await OutcomesAsync(owner));
        Assert.Equal(["allowed", "allowed", "forbidden"], await OutcomesAsync(gm));
        Assert.Equal(["allowed", "forbidden", "forbidden"], await OutcomesAsync(otherPlayer));
        Assert.Equal(["hidden", "hidden", "hidden"], await OutcomesAsync(stranger));
    }

    [Fact]
    public async Task Patch_RenamesAndReplacesTheNotes()
    {
        await factory.ImportSrdAsync();
        var owner = await factory.CreateSignedInUserAsync();
        var created = await owner.CreateCharacterAsync("Aria");

        var response = await PatchAsync(owner, created.Id, new { version = created.Version, name = "  Aria Dawnwhisper  ", notes = "Owes a favour." });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.ReadCharacterAsync();
        Assert.Equal(("Aria Dawnwhisper", "Owes a favour."), (updated.Name, updated.Notes));
        Assert.NotEqual(created.Version, updated.Version);
        // La réponse est ce qui est enregistré.
        var read = await GetAsync(owner, created.Id);
        Assert.Equal((updated.Name, updated.Notes, updated.Version), (read.Name, read.Notes, read.Version));
    }

    [Fact]
    public async Task Patch_LeavesTheFieldsItDoesNotSendUnchanged()
    {
        await factory.ImportSrdAsync();
        var owner = await factory.CreateSignedInUserAsync();
        var created = await owner.CreateCharacterAsync("Aria");

        var withNotes = await (await PatchAsync(owner, created.Id, new { version = created.Version, notes = "Owes a favour." })).ReadCharacterAsync();
        var renamed = await (await PatchAsync(owner, created.Id, new { version = withNotes.Version, name = "Aria II" })).ReadCharacterAsync();
        // Des notes vides les effacent : ce n'est pas « absent ».
        var cleared = await (await PatchAsync(owner, created.Id, new { version = renamed.Version, notes = "" })).ReadCharacterAsync();

        Assert.Equal(("Aria", "Owes a favour."), (withNotes.Name, withNotes.Notes));
        Assert.Equal(("Aria II", "Owes a favour."), (renamed.Name, renamed.Notes));
        Assert.Equal(("Aria II", ""), (cleared.Name, cleared.Notes));
    }

    [Fact]
    public async Task Patch_WithAStaleVersion_IsAConflict()
    {
        await factory.ImportSrdAsync();
        var owner = await factory.CreateSignedInUserAsync();
        var created = await owner.CreateCharacterAsync("Aria");
        // Une autre fenêtre du joueur a écrit entre-temps.
        (await PatchAsync(owner, created.Id, new { version = created.Version, notes = "From the other tab." })).EnsureSuccessStatusCode();

        var response = await PatchAsync(owner, created.Id, new { version = created.Version, name = "Overwritten?" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var read = await GetAsync(owner, created.Id);
        Assert.Equal(("Aria", "From the other tab."), (read.Name, read.Notes));
    }

    [Theory]
    [InlineData("name", "   ", 1)]
    [InlineData("name", "a", Character.NameMaxLength + 1)]
    [InlineData("notes", "a", Character.NotesMaxLength + 1)]
    public async Task Patch_RejectsAnInvalidValue(string field, string part, int repeat)
    {
        await factory.ImportSrdAsync();
        var owner = await factory.CreateSignedInUserAsync();
        var created = await owner.CreateCharacterAsync();
        var body = new Dictionary<string, object> { ["version"] = created.Version, [field] = string.Concat(Enumerable.Repeat(part, repeat)) };

        var response = await PatchAsync(owner, created.Id, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Equal([field], problem!.Errors.Keys);
    }

    [Theory]
    [InlineData("""{ "name": "No version" }""")]                       // version absente
    [InlineData("""{ "version": -1, "name": "Negative" }""")]          // version hors de uint
    [InlineData("""{ "version": 1, "build": { "species": "elf" } }""")] // le build a sa propre route
    public async Task Patch_RejectsAMalformedBody(string body)
    {
        await factory.ImportSrdAsync();
        var owner = await factory.CreateSignedInUserAsync();
        var created = await owner.CreateCharacterAsync();

        var response = await owner.Client.PatchAsync($"/api/characters/{created.Id}", new StringContent(body, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task PatchAndDelete_AreForTheOwnerOnly()
    {
        await factory.ImportSrdAsync();
        var gm = await factory.CreateSignedInUserAsync();
        var owner = await factory.CreateSignedInUserAsync();
        var otherPlayer = await factory.CreateSignedInUserAsync();
        var stranger = await factory.CreateSignedInUserAsync();
        var campaign = await gm.CreateCampaignAsync();
        await gm.InvitePlayerAsync(campaign.Id, owner);
        await gm.InvitePlayerAsync(campaign.Id, otherPlayer);
        var created = await owner.CreateCharacterAsync("Aria");
        await factory.UpdateCharacterAsync(created.Id, c => c.CampaignId = campaign.Id);
        var version = (await GetAsync(owner, created.Id)).Version;

        // Les membres de la campagne voient le personnage : 403. Les autres ne le voient pas : 404.
        foreach (var (user, expected) in new[] { (gm, HttpStatusCode.Forbidden), (otherPlayer, HttpStatusCode.Forbidden), (stranger, HttpStatusCode.NotFound) })
        {
            Assert.Equal(expected, (await PatchAsync(user, created.Id, new { version, name = "Taken" })).StatusCode);
            Assert.Equal(expected, (await user.Client.DeleteAsync($"/api/characters/{created.Id}")).StatusCode);
        }

        var read = await GetAsync(owner, created.Id);
        Assert.Equal(("Aria", version), (read.Name, read.Version));
    }

    [Fact]
    public async Task Delete_RemovesTheCharacter()
    {
        await factory.ImportSrdAsync();
        var owner = await factory.CreateSignedInUserAsync();
        var created = await owner.CreateCharacterAsync();

        var response = await owner.Client.DeleteAsync($"/api/characters/{created.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await owner.Client.GetAsync($"/api/characters/{created.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await owner.Client.DeleteAsync($"/api/characters/{created.Id}")).StatusCode);
        Assert.Empty(await ListNamesAsync(owner));
    }

    [Fact]
    public async Task DeletingTheOwnersAccount_DeletesTheirCharacters()
    {
        await factory.ImportSrdAsync();
        var owner = await factory.CreateSignedInUserAsync();
        var created = await owner.CreateCharacterAsync();

        await owner.DeleteAccountAsync();

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.False(await db.Characters.AnyAsync(c => c.Id == created.Id));
    }

    private static CharacterBuild ElfBard() =>
        JsonSerializer.Deserialize<CharacterBuild>(CharacterHelpers.ElfBardBuild, RulesJson.Options)!;

    private static async Task<CharacterDetails> GetAsync(SignedInUser viewer, Guid characterId)
    {
        var response = await viewer.Client.GetAsync($"/api/characters/{characterId}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.ReadCharacterAsync();
    }

    private static Task<HttpResponseMessage> PatchAsync(SignedInUser user, Guid characterId, object body) =>
        user.Client.PatchAsJsonAsync($"/api/characters/{characterId}", body);

    private static async Task<List<string>> ListNamesAsync(SignedInUser user)
    {
        var summaries = await user.Client.GetFromJsonAsync<List<CharacterSummary>>("/api/characters", RulesJson.Options);
        return [.. summaries!.Select(s => s.Name)];
    }

    // Utilisateur authentifié tel que le verrait un hub : seul l'identifiant (NameIdentifier) compte.
    private static ClaimsPrincipal PrincipalOf(SignedInUser user) =>
        new(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, user.Id.ToString())], authenticationType: "Test"));
}
