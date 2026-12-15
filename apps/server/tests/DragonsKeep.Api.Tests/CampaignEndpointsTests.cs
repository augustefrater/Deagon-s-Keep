using System.Net;
using System.Net.Http.Json;
using DragonsKeep.Api.Campaigns;
using DragonsKeep.Api.Tests.Infrastructure;
using DragonsKeep.Infrastructure;
using DragonsKeep.Infrastructure.Campaigns;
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
        var delete = new HttpRequestMessage(HttpMethod.Delete, "/api/account")
        {
            Content = JsonContent.Create(new { currentPassword = AuthHelpers.Password }),
        };
        (await gm.Client.SendAsync(delete)).EnsureSuccessStatusCode();

        // Le jeton d'accès reste valide jusqu'à son expiration, mais le compte n'existe plus.
        var response = await gm.Client.PostAsJsonAsync("/api/campaigns", new { name = "Orphan" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
