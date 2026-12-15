using System.Net.Http.Json;
using DragonsKeep.Api.Campaigns;
using DragonsKeep.Infrastructure;
using DragonsKeep.Infrastructure.Campaigns;
using Microsoft.Extensions.DependencyInjection;

namespace DragonsKeep.Api.Tests.Infrastructure;

internal static class CampaignHelpers
{
    /// <summary>Crée une campagne via l'API : l'utilisateur en devient le MJ.</summary>
    public static async Task<CampaignDetails> CreateCampaignAsync(this SignedInUser gm, string name = "Test Campaign")
    {
        var response = await gm.Client.PostAsJsonAsync("/api/campaigns", new { name });
        response.EnsureSuccessStatusCode();
        var campaign = await response.Content.ReadFromJsonAsync<CampaignDetails>(ApiJson.Options);
        return campaign ?? throw new InvalidOperationException("Empty campaign response.");
    }

    /// <summary>
    /// Ajoute un joueur directement en base, pour préparer un test.
    /// TODO (feature « rejoindre ») : remplacer par le vrai parcours, invitation puis join, là où c'est naturel.
    /// </summary>
    public static async Task AddPlayerAsync(this ApiFactory factory, Guid campaignId, SignedInUser player)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.CampaignMembers.Add(new CampaignMember { CampaignId = campaignId, UserId = player.Id, Role = CampaignRole.Player });
        await db.SaveChangesAsync();
    }
}
