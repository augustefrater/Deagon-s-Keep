using System.Text.Json.Serialization;
using DragonsKeep.Infrastructure.Characters;
using DragonsKeep.Rules.Characters;

namespace DragonsKeep.Api.Characters;

/// <summary>Un build à évaluer, sans personnage enregistré : la fiche et les erreurs, rien n'est stocké.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record EvaluateCharacterRequest(CharacterBuild Build);

public sealed record CreateCharacterRequest(string Name);

/// <summary>
/// Un champ absent (ou null) n'est pas modifié ; des notes vides les effacent. <c>Version</c> est obligatoire :
/// c'est celle du personnage tel que le client l'a lu. Un champ inconnu (par exemple <c>build</c>, qui a sa propre
/// route) donne 400 au lieu d'être ignoré en silence.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record UpdateCharacterRequest(uint Version, string? Name = null, string? Notes = null);

/// <summary>Le build entier, qui remplace celui du brouillon, et la version lue.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ReplaceBuildRequest(CharacterBuild Build, uint Version);

/// <summary>Les 6 valeurs tirées, à répartir dans <c>abilityScores.base</c>.</summary>
public sealed record AbilityRollsResponse(IReadOnlyList<int> Rolled);

/// <summary>
/// Une ligne de la liste « mes personnages ». <c>Species</c> et <c>Class</c> sont des slugs, null tant qu'ils ne
/// sont pas choisis ; le client a leurs noms par /api/rules.
/// </summary>
public sealed record CharacterSummary(
    Guid Id,
    string Name,
    CharacterStatus Status,
    int Level,
    string? Species,
    string? Class,
    CharacterCampaign? Campaign,
    DateTimeOffset UpdatedAt);

/// <summary>La campagne d'un personnage, pour l'afficher dans la liste sans seconde requête.</summary>
public sealed record CharacterCampaign(Guid Id, string Name);

/// <summary>
/// Un personnage, avec la fiche recalculée par le moteur. <c>Sheet</c> est null si le build est trop incomplet ;
/// <c>Notes</c> est null pour tout autre utilisateur que le propriétaire ; <c>Version</c> est à renvoyer dans les
/// écritures (409 si le personnage a changé entre-temps).
/// </summary>
public sealed record CharacterDetails(
    Guid Id,
    string Name,
    CharacterStatus Status,
    int Level,
    Guid OwnerId,
    Guid? CampaignId,
    uint Version,
    CharacterBuild Build,
    CharacterState? State,
    CharacterSheet? Sheet,
    IReadOnlyList<CharacterError> Errors,
    string? Notes);
