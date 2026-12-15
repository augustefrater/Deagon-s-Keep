using System.Net.Http.Json;
using DragonsKeep.Api.Campaigns;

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

    /// <summary>Crée une invitation via l'API, en tant que MJ de la campagne.</summary>
    public static async Task<CampaignInviteResponse> CreateInviteAsync(this SignedInUser gm, Guid campaignId)
    {
        var response = await gm.Client.PostAsync($"/api/campaigns/{campaignId}/invites", content: null);
        response.EnsureSuccessStatusCode();
        var invite = await response.Content.ReadFromJsonAsync<CampaignInviteResponse>(ApiJson.Options);
        return invite ?? throw new InvalidOperationException("Empty invite response.");
    }

    /// <summary>Fait entrer un joueur dans la campagne par le vrai parcours : le MJ crée une invitation, le joueur la saisit.</summary>
    public static async Task InvitePlayerAsync(this SignedInUser gm, Guid campaignId, SignedInUser player)
    {
        var invite = await gm.CreateInviteAsync(campaignId);
        var response = await player.Client.PostAsJsonAsync("/api/campaigns/join", new { code = invite.Code });
        response.EnsureSuccessStatusCode();
    }
}
