using System.Net;
using System.Net.Http.Json;
using DragonsKeep.Api.Campaigns;
using DragonsKeep.Api.Tests.Infrastructure;
using DragonsKeep.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DragonsKeep.Api.Tests;

[Collection(ApiCollectionDefinition.Name)]
public sealed class CampaignInviteEndpointsTests(ApiFactory factory)
{
    [Fact]
    public async Task Create_AsGm_Returns201WithCodeValidForSevenDays()
    {
        var gm = await factory.CreateSignedInUserAsync();
        var campaign = await gm.CreateCampaignAsync();

        var response = await gm.Client.PostAsync($"/api/campaigns/{campaign.Id}/invites", content: null);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var invite = await response.Content.ReadFromJsonAsync<CampaignInviteResponse>(ApiJson.Options);
        Assert.NotNull(invite);
        Assert.Equal(8, invite.Code.Length);
        Assert.All(invite.Code, c => Assert.Contains(c, InviteCodes.Alphabet));
        // ExpiresAt est calculé juste avant l'enregistrement, CreatedAt pendant : quelques millisecondes d'écart.
        Assert.Equal(invite.CreatedAt + TimeSpan.FromDays(7), invite.ExpiresAt, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task Create_SeveralTimes_GivesDifferentCodes()
    {
        var gm = await factory.CreateSignedInUserAsync();
        var campaign = await gm.CreateCampaignAsync();

        var first = await gm.CreateInviteAsync(campaign.Id);
        var second = await gm.CreateInviteAsync(campaign.Id);

        Assert.NotEqual(first.Code, second.Code);
    }

    [Fact]
    public async Task Create_AsPlayer_Returns403()
    {
        var gm = await factory.CreateSignedInUserAsync();
        var player = await factory.CreateSignedInUserAsync();
        var campaign = await gm.CreateCampaignAsync();
        await factory.AddPlayerAsync(campaign.Id, player);

        var response = await player.Client.PostAsync($"/api/campaigns/{campaign.Id}/invites", content: null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Create_AsNonMember_Returns404()
    {
        var gm = await factory.CreateSignedInUserAsync();
        var outsider = await factory.CreateSignedInUserAsync();
        var campaign = await gm.CreateCampaignAsync();

        var response = await outsider.Client.PostAsync($"/api/campaigns/{campaign.Id}/invites", content: null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Routes_WithoutToken_Return401()
    {
        var gm = await factory.CreateSignedInUserAsync();
        var campaign = await gm.CreateCampaignAsync();
        var invite = await gm.CreateInviteAsync(campaign.Id);
        var anonymous = factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsync($"/api/campaigns/{campaign.Id}/invites", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync($"/api/campaigns/{campaign.Id}/invites")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.DeleteAsync($"/api/campaigns/{campaign.Id}/invites/{invite.Id}")).StatusCode);
    }

    [Fact]
    public async Task List_ReturnsOnlyActiveInvites_MostRecentFirst()
    {
        var gm = await factory.CreateSignedInUserAsync();
        var campaign = await gm.CreateCampaignAsync();
        var expired = await gm.CreateInviteAsync(campaign.Id);
        var revoked = await gm.CreateInviteAsync(campaign.Id);
        var older = await gm.CreateInviteAsync(campaign.Id);
        var newer = await gm.CreateInviteAsync(campaign.Id);
        await ExpireAsync(expired.Id);
        (await gm.Client.DeleteAsync($"/api/campaigns/{campaign.Id}/invites/{revoked.Id}")).EnsureSuccessStatusCode();

        var invites = await gm.Client.GetFromJsonAsync<List<CampaignInviteResponse>>(
            $"/api/campaigns/{campaign.Id}/invites", ApiJson.Options);

        Assert.Equal([newer.Id, older.Id], invites!.Select(i => i.Id));
    }

    [Fact]
    public async Task List_AsPlayer_Returns403()
    {
        var gm = await factory.CreateSignedInUserAsync();
        var player = await factory.CreateSignedInUserAsync();
        var campaign = await gm.CreateCampaignAsync();
        await factory.AddPlayerAsync(campaign.Id, player);

        var response = await player.Client.GetAsync($"/api/campaigns/{campaign.Id}/invites");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Revoke_AsGm_Returns204AndKeepsTheRowWithRevokedAt()
    {
        var gm = await factory.CreateSignedInUserAsync();
        var campaign = await gm.CreateCampaignAsync();
        var invite = await gm.CreateInviteAsync(campaign.Id);

        var first = await gm.Client.DeleteAsync($"/api/campaigns/{campaign.Id}/invites/{invite.Id}");
        var second = await gm.Client.DeleteAsync($"/api/campaigns/{campaign.Id}/invites/{invite.Id}");

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, second.StatusCode);
        Assert.Empty((await gm.Client.GetFromJsonAsync<List<CampaignInviteResponse>>($"/api/campaigns/{campaign.Id}/invites"))!);

        // Révoquer ne supprime pas : la ligne reste, avec sa date de révocation.
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var stored = await db.CampaignInvites.SingleAsync(i => i.Id == invite.Id);
        Assert.NotNull(stored.RevokedAt);
    }

    [Fact]
    public async Task Revoke_AsPlayer_Returns403AndKeepsInviteActive()
    {
        var gm = await factory.CreateSignedInUserAsync();
        var player = await factory.CreateSignedInUserAsync();
        var campaign = await gm.CreateCampaignAsync();
        await factory.AddPlayerAsync(campaign.Id, player);
        var invite = await gm.CreateInviteAsync(campaign.Id);

        var response = await player.Client.DeleteAsync($"/api/campaigns/{campaign.Id}/invites/{invite.Id}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Single((await gm.Client.GetFromJsonAsync<List<CampaignInviteResponse>>($"/api/campaigns/{campaign.Id}/invites"))!);
    }

    [Fact]
    public async Task Revoke_InviteOfAnotherCampaign_Returns404AndKeepsItActive()
    {
        // Le même MJ mène deux campagnes : il ne révoque l'invitation de B qu'en passant par B.
        var gm = await factory.CreateSignedInUserAsync();
        var campaignA = await gm.CreateCampaignAsync("A");
        var campaignB = await gm.CreateCampaignAsync("B");
        var inviteOfB = await gm.CreateInviteAsync(campaignB.Id);

        var response = await gm.Client.DeleteAsync($"/api/campaigns/{campaignA.Id}/invites/{inviteOfB.Id}");
        var unknown = await gm.Client.DeleteAsync($"/api/campaigns/{campaignA.Id}/invites/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Single((await gm.Client.GetFromJsonAsync<List<CampaignInviteResponse>>($"/api/campaigns/{campaignB.Id}/invites"))!);
    }

    [Fact]
    public async Task DeletingCampaign_DeletesItsInvites()
    {
        var gm = await factory.CreateSignedInUserAsync();
        var campaign = await gm.CreateCampaignAsync();
        await gm.CreateInviteAsync(campaign.Id);

        (await gm.Client.DeleteAsync($"/api/campaigns/{campaign.Id}")).EnsureSuccessStatusCode();

        // Aucun code n'a supprimé les invitations : c'est la cascade de la base (point d'extension 3).
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.False(await db.CampaignInvites.AnyAsync(i => i.CampaignId == campaign.Id));
    }

    // Une invitation expirée se prépare en base : pas besoin de faux TimeProvider.
    private async Task ExpireAsync(Guid inviteId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var invite = await db.CampaignInvites.SingleAsync(i => i.Id == inviteId);
        invite.ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-1);
        await db.SaveChangesAsync();
    }
}
