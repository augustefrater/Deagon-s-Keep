namespace DragonsKeep.Infrastructure.Campaigns;

/// <summary>
/// Rôle d'un utilisateur dans une campagne donnée. Il décide de ses permissions et de ce qu'il voit :
/// c'est aussi l'« audience » (vue MJ ou vue joueurs).
/// Stocké en texte minuscule (« gm », « player ») en base et en JSON.
/// </summary>
public enum CampaignRole
{
    Gm,
    Player,
}
