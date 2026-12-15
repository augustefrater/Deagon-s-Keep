using System.Security.Claims;
using DragonsKeep.Api.Auth;
using DragonsKeep.Infrastructure;
using DragonsKeep.Infrastructure.Campaigns;
using Microsoft.AspNetCore.Http.HttpResults;

namespace DragonsKeep.Api.Campaigns;

/// <summary>Campagnes : création, consultation, liste, suppression.</summary>
public static class CampaignEndpoints
{
    public static IEndpointRouteBuilder MapCampaignEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/campaigns")
            .WithTags("Campaigns")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("", CreateCampaignAsync)
            .WithSummary("Create a campaign. The signed-in user becomes its game master.");

        return routes;
    }

    private static async Task<Results<Created<CampaignDetails>, ValidationProblem, ProblemHttpResult>> CreateCampaignAsync(
        CreateCampaignRequest request,
        ClaimsPrincipal principal,
        AppDbContext db)
    {
        var name = request.Name.Trim();
        if (name.Length is 0 or > Campaign.NameMaxLength)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["name"] = [$"The campaign name must contain between 1 and {Campaign.NameMaxLength} characters."],
            });
        }

        // Le jeton peut encore être valide alors que le compte a été supprimé entre-temps.
        var user = await db.Users.FindAsync(principal.GetUserId());
        if (user is null)
        {
            return TypedResults.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Account not found.");
        }

        var campaign = new Campaign { Name = name };
        campaign.Members.Add(new CampaignMember { User = user, Role = CampaignRole.Gm });
        db.Campaigns.Add(campaign);

        // Un seul SaveChangesAsync = une seule transaction : la campagne n'existe jamais sans son MJ.
        await db.SaveChangesAsync();

        var gm = campaign.Members[0];
        return TypedResults.Created(
            $"/api/campaigns/{campaign.Id}",
            new CampaignDetails(
                campaign.Id,
                campaign.Name,
                CampaignRole.Gm,
                campaign.CreatedAt,
                [new CampaignMemberResponse(user.Id, user.DisplayName, gm.Role, gm.CreatedAt)]));
    }
}
