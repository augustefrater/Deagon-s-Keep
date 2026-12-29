using System.Text.Json.Serialization;
using DragonsKeep.Rules.Characters;

namespace DragonsKeep.Api.Characters;

/// <summary>Un build à évaluer, sans personnage enregistré : la fiche et les erreurs, rien n'est stocké.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record EvaluateCharacterRequest(CharacterBuild Build);
