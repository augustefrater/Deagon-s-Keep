using DragonsKeep.Infrastructure.Campaigns;

namespace DragonsKeep.Api.Campaigns;

public sealed record CreateCampaignRequest(string Name);

/// <summary>Une ligne de la liste « mes campagnes ». <c>PlayerCount</c> ne compte pas le MJ.</summary>
public sealed record CampaignSummary(Guid Id, string Name, CampaignRole Role, int PlayerCount, DateTimeOffset CreatedAt);

/// <summary>Les campagnes de l'utilisateur connecté, séparées selon son rôle, chaque liste de la plus récente à la plus ancienne.</summary>
public sealed record MyCampaigns(IReadOnlyList<CampaignSummary> Gm, IReadOnlyList<CampaignSummary> Player);

/// <summary>Une campagne vue par l'un de ses membres. <c>Role</c> est le rôle de l'utilisateur connecté.</summary>
public sealed record CampaignDetails(
    Guid Id,
    string Name,
    CampaignRole Role,
    DateTimeOffset CreatedAt,
    IReadOnlyList<CampaignMemberResponse> Members);

/// <summary>Un membre tel que les autres membres le voient : jamais son email.</summary>
public sealed record CampaignMemberResponse(Guid UserId, string DisplayName, CampaignRole Role, DateTimeOffset JoinedAt);
