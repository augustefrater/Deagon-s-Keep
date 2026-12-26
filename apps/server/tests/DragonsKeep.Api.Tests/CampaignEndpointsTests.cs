using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using DragonsKeep.Api.Campaigns;
using DragonsKeep.Api.Tests.Infrastructure;
using DragonsKeep.Infrastructure;
using DragonsKeep.Infrastructure.Campaigns;
using DragonsKeep.Infrastructure.Rules;
using DragonsKeep.SrdImport;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DragonsKeep.Api.Tests;

[Collection(ApiCollectionDefinition.Name)]
public sealed class CampaignEndpointsTests(ApiFactory factory)
{
    [Fact]
    public async Task Create_ReturnsCampaignWithCreatorAsGm()
    {
        var gm = await factory.CreateSignedInUserAsync();

        var response = await gm.Client.PostAsJsonAsync("/api/campaigns", new { name = "  La Crypte du Roi-Liche  " });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var campaign = await response.Content.ReadFromJsonAsync<CampaignDetails>(ApiJson.Options);
        Assert.NotNull(campaign);
        Assert.Equal($"/api/campaigns/{campaign.Id}", response.Headers.Location?.OriginalString);
        Assert.Equal(7, campaign.Id.Version);
        Assert.Equal("La Crypte du Roi-Liche", campaign.Name);
        Assert.Equal(CampaignRole.Gm, campaign.Role);
        var member = Assert.Single(campaign.Members);
        Assert.Equal("Test User", member.DisplayName);
        Assert.Equal(CampaignRole.Gm, member.Role);
    }

    [Fact]
    public async Task Create_LinksCampaignToCurrentRulesetVersion()
    {
        // Le SRD est importé (ou l'était déjà) : il existe une version courante, mais d'autres tests de la
        // collection ont pu en importer de plus récentes. La version attendue est donc relue en base.
        await using (var importScope = factory.Services.CreateAsyncScope())
        {
            var importDb = importScope.ServiceProvider.GetRequiredService<AppDbContext>();
            await new SrdImporter(importDb, TimeProvider.System).ImportAsync(SrdFiles.Repository);
        }

        var gm = await factory.CreateSignedInUserAsync();
        var response = await gm.Client.PostAsJsonAsync("/api/campaigns", new { name = "Le Codex des Marées" });
        var campaign = await response.Content.ReadFromJsonAsync<CampaignDetails>(ApiJson.Options);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var current = await db.RulesetVersions.CurrentIdAsync();
        Assert.NotNull(current);
        Assert.Equal(current, await db.Campaigns.Where(c => c.Id == campaign!.Id).Select(c => c.RulesetVersionId).SingleAsync());
    }

    [Fact]
    public async Task Create_SerializesRoleAsLowercaseText()
    {
        var gm = await factory.CreateSignedInUserAsync();

        var response = await gm.Client.PostAsJsonAsync("/api/campaigns", new { name = "Les Brumes de Valcendre" });

        // Le front attend 'gm' | 'player' (apps/web/src/features/campaigns/campaign-types.ts).
        var json = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"role\":\"gm\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Create_StoresCampaignAndGmMembershipInDatabase()
    {
        var gm = await factory.CreateSignedInUserAsync();

        var response = await gm.Client.PostAsJsonAsync("/api/campaigns", new { name = "La Citadelle engloutie" });
        var campaign = await response.Content.ReadFromJsonAsync<CampaignDetails>(ApiJson.Options);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var membership = await db.CampaignMembers.SingleAsync(m => m.CampaignId == campaign!.Id);
        Assert.Equal(CampaignRole.Gm, membership.Role);
        Assert.Equal(campaign!.Members[0].UserId, membership.UserId);
    }

    [Theory]
    [InlineData("   ")]
    [InlineData("A campaign name that is far too long to be accepted by the server, because it goes over one hundred chars")]
    public async Task Create_WithInvalidName_ReturnsValidationProblem(string name)
    {
        var gm = await factory.CreateSignedInUserAsync();

        var response = await gm.Client.PostAsJsonAsync("/api/campaigns", new { name });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("name", problem!.Errors.Keys);
    }

    [Fact]
    public async Task Create_WithoutToken_Returns401()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/campaigns", new { name = "Anonymous" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Create_AfterAccountDeletion_Returns401()
    {
        var gm = await factory.CreateSignedInUserAsync();
        await gm.DeleteAccountAsync();

        // Le jeton d'accès reste valide jusqu'à son expiration, mais le compte n'existe plus.
        var response = await gm.Client.PostAsJsonAsync("/api/campaigns", new { name = "Orphan" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task List_SplitsCampaignsByRole_WithPlayerCountWithoutGm()
    {
        var alice = await factory.CreateSignedInUserAsync();
        var bob = await factory.CreateSignedInUserAsync();
        var carol = await factory.CreateSignedInUserAsync();
        var aliceRuns = await alice.CreateCampaignAsync("Campagne d'Alice");
        var bobRuns = await bob.CreateCampaignAsync("Campagne de Bob");
        await bob.InvitePlayerAsync(bobRuns.Id, alice);
        await bob.InvitePlayerAsync(bobRuns.Id, carol);

        var mine = await alice.Client.GetFromJsonAsync<MyCampaigns>("/api/campaigns", ApiJson.Options);

        Assert.NotNull(mine);
        var gm = Assert.Single(mine.Gm);
        Assert.Equal((aliceRuns.Id, "Campagne d'Alice", CampaignRole.Gm, 0), (gm.Id, gm.Name, gm.Role, gm.PlayerCount));
        var player = Assert.Single(mine.Player);
        Assert.Equal((bobRuns.Id, "Campagne de Bob", CampaignRole.Player, 2), (player.Id, player.Name, player.Role, player.PlayerCount));
    }

    [Fact]
    public async Task List_SortsEachListByMostRecentFirst()
    {
        var gm = await factory.CreateSignedInUserAsync();
        var first = await gm.CreateCampaignAsync("Première");
        var second = await gm.CreateCampaignAsync("Deuxième");
        var third = await gm.CreateCampaignAsync("Troisième");

        var mine = await gm.Client.GetFromJsonAsync<MyCampaigns>("/api/campaigns", ApiJson.Options);

        Assert.Equal([third.Id, second.Id, first.Id], mine!.Gm.Select(c => c.Id));
        Assert.Empty(mine.Player);
    }

    [Fact]
    public async Task List_ForUserWithoutCampaigns_ReturnsTwoEmptyLists()
    {
        var newcomer = await factory.CreateSignedInUserAsync();
        await (await factory.CreateSignedInUserAsync()).CreateCampaignAsync("Pas la sienne");

        var json = await newcomer.Client.GetStringAsync("/api/campaigns");

        // Le front reçoit toujours les deux clés, jamais null.
        Assert.Equal("""{"gm":[],"player":[]}""", json);
    }

    [Fact]
    public async Task List_WithoutToken_Returns401()
    {
        var response = await factory.CreateClient().GetAsync("/api/campaigns");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Get_AsGm_ReturnsCampaignWithMembers()
    {
        var gm = await factory.CreateSignedInUserAsync();
        var player = await factory.CreateSignedInUserAsync();
        var created = await gm.CreateCampaignAsync("La Crypte du Roi-Liche");
        await gm.InvitePlayerAsync(created.Id, player);

        var campaign = await gm.Client.GetFromJsonAsync<CampaignDetails>($"/api/campaigns/{created.Id}", ApiJson.Options);

        Assert.NotNull(campaign);
        Assert.Equal("La Crypte du Roi-Liche", campaign.Name);
        Assert.Equal(CampaignRole.Gm, campaign.Role);
        Assert.Collection(
            campaign.Members,
            member => Assert.Equal((gm.Id, CampaignRole.Gm), (member.UserId, member.Role)),
            member => Assert.Equal((player.Id, CampaignRole.Player), (member.UserId, member.Role)));
    }

    [Fact]
    public async Task Get_AsPlayer_ReturnsPlayerRoleAndNoEmails()
    {
        var gm = await factory.CreateSignedInUserAsync();
        var player = await factory.CreateSignedInUserAsync();
        var created = await gm.CreateCampaignAsync();
        await gm.InvitePlayerAsync(created.Id, player);

        var response = await player.Client.GetAsync($"/api/campaigns/{created.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain(gm.Email, json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(player.Email, json, StringComparison.OrdinalIgnoreCase);
        var campaign = await response.Content.ReadFromJsonAsync<CampaignDetails>(ApiJson.Options);
        Assert.Equal(CampaignRole.Player, campaign!.Role);
        Assert.Equal(2, campaign.Members.Count);
    }

    [Fact]
    public async Task Get_AsNonMember_Returns404LikeAnUnknownCampaign()
    {
        var gm = await factory.CreateSignedInUserAsync();
        var outsider = await factory.CreateSignedInUserAsync();
        var created = await gm.CreateCampaignAsync();

        var notMember = await outsider.Client.GetAsync($"/api/campaigns/{created.Id}");
        var unknown = await outsider.Client.GetAsync($"/api/campaigns/{Guid.CreateVersion7()}");

        // Même réponse dans les deux cas : un non-membre ne peut pas savoir si la campagne existe.
        Assert.Equal(HttpStatusCode.NotFound, notMember.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal("application/problem+json", notMember.Content.Headers.ContentType?.MediaType);
        var notMemberProblem = await notMember.Content.ReadFromJsonAsync<ProblemDetails>();
        var unknownProblem = await unknown.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(unknownProblem!.Title, notMemberProblem!.Title);
        Assert.Equal(unknownProblem.Detail, notMemberProblem.Detail);
    }

    [Fact]
    public async Task Get_WithoutToken_Returns401()
    {
        var gm = await factory.CreateSignedInUserAsync();
        var created = await gm.CreateCampaignAsync();

        var response = await factory.CreateClient().GetAsync($"/api/campaigns/{created.Id}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Delete_AsGm_Returns204AndRemovesCampaignForEveryMember()
    {
        var gm = await factory.CreateSignedInUserAsync();
        var player = await factory.CreateSignedInUserAsync();
        var campaign = await gm.CreateCampaignAsync();
        await gm.InvitePlayerAsync(campaign.Id, player);

        var response = await gm.Client.DeleteAsync($"/api/campaigns/{campaign.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        foreach (var member in new[] { gm, player })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await member.Client.GetAsync($"/api/campaigns/{campaign.Id}")).StatusCode);
            var mine = await member.Client.GetFromJsonAsync<MyCampaigns>("/api/campaigns", ApiJson.Options);
            Assert.Empty(mine!.Gm);
            Assert.Empty(mine.Player);
        }

        // Les adhésions sont parties avec la campagne, par ON DELETE CASCADE.
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.False(await db.CampaignMembers.AnyAsync(m => m.CampaignId == campaign.Id));
    }

    [Fact]
    public async Task Delete_AsPlayer_Returns403AndKeepsCampaign()
    {
        var gm = await factory.CreateSignedInUserAsync();
        var player = await factory.CreateSignedInUserAsync();
        var campaign = await gm.CreateCampaignAsync();
        await gm.InvitePlayerAsync(campaign.Id, player);

        var response = await player.Client.DeleteAsync($"/api/campaigns/{campaign.Id}");

        // Le joueur sait que la campagne existe : 403, pas 404.
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(HttpStatusCode.OK, (await gm.Client.GetAsync($"/api/campaigns/{campaign.Id}")).StatusCode);
    }

    [Fact]
    public async Task Delete_AsNonMemberOrUnknownId_Returns404AndKeepsCampaign()
    {
        var gm = await factory.CreateSignedInUserAsync();
        var outsider = await factory.CreateSignedInUserAsync();
        var campaign = await gm.CreateCampaignAsync();

        var asOutsider = await outsider.Client.DeleteAsync($"/api/campaigns/{campaign.Id}");
        var unknown = await gm.Client.DeleteAsync($"/api/campaigns/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, asOutsider.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await gm.Client.GetAsync($"/api/campaigns/{campaign.Id}")).StatusCode);
    }

    [Fact]
    public async Task Delete_ByGmOfOneCampaignAndPlayerOfAnother_DependsOnRoleInEach()
    {
        var alice = await factory.CreateSignedInUserAsync();
        var bob = await factory.CreateSignedInUserAsync();
        var aliceRuns = await alice.CreateCampaignAsync();
        var bobRuns = await bob.CreateCampaignAsync();
        await bob.InvitePlayerAsync(bobRuns.Id, alice);

        Assert.Equal(HttpStatusCode.NoContent, (await alice.Client.DeleteAsync($"/api/campaigns/{aliceRuns.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await alice.Client.DeleteAsync($"/api/campaigns/{bobRuns.Id}")).StatusCode);
    }

    [Fact]
    public async Task Delete_WithoutToken_Returns401()
    {
        var gm = await factory.CreateSignedInUserAsync();
        var campaign = await gm.CreateCampaignAsync();

        var response = await factory.CreateClient().DeleteAsync($"/api/campaigns/{campaign.Id}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task DeleteAccount_OfGm_DeletesTheCampaignsTheyRun()
    {
        var gm = await factory.CreateSignedInUserAsync();
        var player = await factory.CreateSignedInUserAsync();
        var campaign = await gm.CreateCampaignAsync();
        await gm.InvitePlayerAsync(campaign.Id, player);

        await gm.DeleteAccountAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await player.Client.GetAsync($"/api/campaigns/{campaign.Id}")).StatusCode);
        var mine = await player.Client.GetFromJsonAsync<MyCampaigns>("/api/campaigns", ApiJson.Options);
        Assert.Empty(mine!.Player);
    }

    [Fact]
    public async Task DeleteAccount_OfPlayer_KeepsTheCampaignWithoutThem()
    {
        var gm = await factory.CreateSignedInUserAsync();
        var player = await factory.CreateSignedInUserAsync();
        var otherGm = await factory.CreateSignedInUserAsync();
        var campaign = await gm.CreateCampaignAsync();
        var playerRuns = await player.CreateCampaignAsync();
        await gm.InvitePlayerAsync(campaign.Id, player);
        await player.InvitePlayerAsync(playerRuns.Id, otherGm);

        await player.DeleteAccountAsync();

        // La campagne de gm continue sans lui...
        var details = await gm.Client.GetFromJsonAsync<CampaignDetails>($"/api/campaigns/{campaign.Id}", ApiJson.Options);
        var remaining = Assert.Single(details!.Members);
        Assert.Equal(gm.Id, remaining.UserId);

        // ...tandis que celle qu'il menait a disparu, y compris pour ses joueurs.
        Assert.Equal(HttpStatusCode.NotFound, (await otherGm.Client.GetAsync($"/api/campaigns/{playerRuns.Id}")).StatusCode);
    }

    [Fact]
    public async Task Policies_WithCampaignIdAsResource_CheckTheRoleOutsideHttpRoutes()
    {
        // Chemin qu'utiliseront les hubs SignalR : le campaignId est passé explicitement, sans route HTTP.
        var gm = await factory.CreateSignedInUserAsync();
        var player = await factory.CreateSignedInUserAsync();
        var outsider = await factory.CreateSignedInUserAsync();
        var campaign = await gm.CreateCampaignAsync();
        await gm.InvitePlayerAsync(campaign.Id, player);

        using var scope = factory.Services.CreateScope();
        var authorization = scope.ServiceProvider.GetRequiredService<IAuthorizationService>();
        async Task<bool> IsAllowedAsync(SignedInUser user, string policy) =>
            (await authorization.AuthorizeAsync(PrincipalOf(user), campaign.Id, policy)).Succeeded;

        Assert.True(await IsAllowedAsync(gm, CampaignPolicies.Member));
        Assert.True(await IsAllowedAsync(gm, CampaignPolicies.Gm));
        Assert.True(await IsAllowedAsync(player, CampaignPolicies.Member));
        Assert.False(await IsAllowedAsync(player, CampaignPolicies.Gm));
        Assert.False(await IsAllowedAsync(outsider, CampaignPolicies.Member));
        Assert.False(await IsAllowedAsync(outsider, CampaignPolicies.Gm));
    }

    // Utilisateur authentifié tel que le verrait un hub : seul l'identifiant (NameIdentifier) compte.
    private static ClaimsPrincipal PrincipalOf(SignedInUser user) =>
        new(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, user.Id.ToString())], authenticationType: "Test"));
}
