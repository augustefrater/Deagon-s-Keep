using DragonsKeep.Rules.Definitions;

namespace DragonsKeep.Rules.Characters;

/// <summary>
/// Points de vie : au niveau 1, le dé de points de vie au maximum ; ensuite la moyenne (moitié du dé + 1) ou un
/// jet du serveur. Le build ne stocke que le résultat du dé : le modificateur de Constitution s'ajoute à chaque
/// calcul, et les PV max suivent la Constitution.
/// </summary>
internal static class HitPoints
{
    private static readonly string[] _firstLevelMethods = ["max"];
    private static readonly string[] _laterLevelMethods = ["average", "roll"];

    public static void Check(IReadOnlyList<ClassLevelBuild> levels, ClassDefinition @class, string path, List<CharacterError> errors)
    {
        for (var i = 0; i < levels.Count; i++)
        {
            var hitPoints = levels[i].HitPoints;
            var levelPath = $"{path}[{i}].hitPoints";
            if (i == 0 && hitPoints.Method != HitPointsMethod.Max)
            {
                errors.Add(new CharacterError($"{levelPath}.method", CharacterErrorCodes.ChoiceInvalid, "At level 1, take the maximum of the hit die.", _firstLevelMethods));
            }
            else if (i > 0 && hitPoints.Method == HitPointsMethod.Max)
            {
                errors.Add(new CharacterError($"{levelPath}.method", CharacterErrorCodes.ChoiceInvalid, "After level 1, take the average or roll the hit die.", _laterLevelMethods));
            }

            if (hitPoints.Method != HitPointsMethod.Roll)
            {
                if (hitPoints.Value is not null)
                {
                    errors.Add(new CharacterError($"{levelPath}.value", CharacterErrorCodes.ChoiceInvalid, "Only a rolled hit die has a value."));
                }
            }
            else if (hitPoints.Value is not { } value)
            {
                errors.Add(new CharacterError($"{levelPath}.value", CharacterErrorCodes.ChoiceMissing, "Roll the hit die for this level."));
            }
            else if (value < 1 || value > @class.HitDie)
            {
                errors.Add(new CharacterError($"{levelPath}.value", CharacterErrorCodes.ChoiceInvalid, $"A d{@class.HitDie} roll is between 1 and {@class.HitDie}."));
            }
        }
    }

    /// <summary>
    /// Pour chaque niveau : le dé, plus le modificateur de Constitution (au moins 1 PV par niveau), plus les bonus
    /// par niveau (Robustesse naine, Résilience draconique).
    /// </summary>
    public static int Maximum(IReadOnlyList<ClassLevelBuild> levels, int hitDie, int constitutionModifier, int bonusPerLevel) =>
        levels.Sum(level => Math.Max(1, DieResult(level.HitPoints, hitDie) + constitutionModifier) + bonusPerLevel);

    // Un jet pas encore fait compte pour la moyenne : le brouillon reste lisible, l'erreur dit ce qui manque.
    private static int DieResult(HitPointsBuild hitPoints, int hitDie) => hitPoints.Method switch
    {
        HitPointsMethod.Max => hitDie,
        HitPointsMethod.Average => (hitDie / 2) + 1,
        HitPointsMethod.Roll => hitPoints.Value ?? ((hitDie / 2) + 1),
        _ => throw new ArgumentOutOfRangeException(nameof(hitPoints), hitPoints.Method, "Unknown hit points method."),
    };
}
