using DragonsKeep.Rules.Characters;

namespace DragonsKeep.Api.Characters;

/// <summary>
/// Les champs du build que le serveur tire lui-même et que le client ne fixe jamais : les caractéristiques tirées
/// (<c>abilityScores.rolled</c>) et le dé de PV tiré (<c>hitPoints.value</c>). À chaque écriture du build, la valeur
/// stockée est reprise et celle reçue est ignorée : sinon, un client choisirait ses jets.
/// </summary>
internal static class ServerManagedFields
{
    public static CharacterBuild KeepStored(CharacterBuild received, CharacterBuild stored) => received with
    {
        AbilityScores = KeepRolled(received.AbilityScores, stored.AbilityScores?.Rolled),
        Classes = [.. received.Classes.Select((@class, index) => KeepHitPointRolls(@class, stored.Classes.ElementAtOrDefault(index)))],
    };

    /// <summary>
    /// Les valeurs tirées ne se perdent jamais, quelle que soit la méthode reçue : on ne tire qu'une fois. Si le
    /// client retire ses caractéristiques, on garde la méthode roll avec ses valeurs, sans répartition.
    /// </summary>
    private static AbilityScoresBuild? KeepRolled(AbilityScoresBuild? received, IReadOnlyList<int>? rolled) =>
        (received, rolled) switch
        {
            (null, null) => null,
            (null, _) => new AbilityScoresBuild { Method = AbilityScoreMethod.Roll, Rolled = rolled },
            _ => received with { Rolled = rolled },
        };

    /// <summary>
    /// Un niveau en roll garde le dé déjà tiré pour ce même niveau ; sinon, pas de valeur (max et average se
    /// déduisent du dé). Rien ne tire ce dé pour l'instant : la montée de niveau (étape 4E) le fera.
    /// </summary>
    private static ClassBuild KeepHitPointRolls(ClassBuild received, ClassBuild? stored) => received with
    {
        Levels = [.. received.Levels.Select((level, index) =>
        {
            var storedHitPoints = stored?.Levels.ElementAtOrDefault(index)?.HitPoints;
            int? value = level.HitPoints.Method == HitPointsMethod.Roll && storedHitPoints?.Method == HitPointsMethod.Roll
                ? storedHitPoints.Value
                : null;
            return level with { HitPoints = level.HitPoints with { Value = value } };
        })],
    };
}
