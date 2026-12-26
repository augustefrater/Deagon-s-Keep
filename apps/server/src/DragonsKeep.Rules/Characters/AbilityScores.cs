using DragonsKeep.Rules.Definitions;

namespace DragonsKeep.Rules.Characters;

/// <summary>
/// Les caractéristiques : valeurs de base (méthode de génération), puis augmentations dans l'ordre (historique,
/// puis dons par niveau, chacune avec son plafond : 20, ou 30 pour une faveur épique), puis effets des capacités,
/// avec leur propre plafond (Champion primitif : jusqu'à 25).
/// </summary>
internal static class AbilityScores
{
    public const int Maximum = 20;

    public const int PointBuyBudget = 27;

    public static readonly IReadOnlyList<int> StandardArray = [15, 14, 13, 12, 10, 8];

    /// <summary>Coût des valeurs de 8 à 15 (SRD 5.2.1, « Ability Score Point Costs »).</summary>
    private static readonly Dictionary<int, int> _pointBuyCosts = new()
    {
        [8] = 0,
        [9] = 1,
        [10] = 2,
        [11] = 3,
        [12] = 4,
        [13] = 5,
        [14] = 7,
        [15] = 9,
    };

    /// <summary>
    /// Vérifie la méthode et renvoie les valeurs de base, ou null s'il en manque (la fiche ne peut pas être calculée).
    /// Une valeur hors règles est signalée mais renvoyée : la fiche reste calculée pour un brouillon.
    /// </summary>
    public static IReadOnlyDictionary<Ability, int>? ReadBase(AbilityScoresBuild scores, List<CharacterError> errors)
    {
        var missing = Enum.GetValues<Ability>().Where(a => !scores.Base.ContainsKey(a)).Select(AbilityCodes.Code).ToList();
        if (missing.Count > 0)
        {
            errors.Add(new CharacterError("abilityScores.base", CharacterErrorCodes.ChoiceMissing, "Assign a score to every ability.", missing));
            return null;
        }

        var values = Enum.GetValues<Ability>().Select(a => scores.Base[a]).ToList();
        switch (scores.Method)
        {
            case AbilityScoreMethod.StandardArray when !SameValues(values, StandardArray):
                errors.Add(Invalid("abilityScores.base", "Use each value of the standard array (15, 14, 13, 12, 10, 8) exactly once."));
                break;

            case AbilityScoreMethod.PointBuy:
                foreach (var (ability, score) in scores.Base.Where(pair => !_pointBuyCosts.ContainsKey(pair.Value)))
                {
                    errors.Add(Invalid($"abilityScores.base.{AbilityCodes.Code(ability)}", $"With point buy, scores go from 8 to 15 ({score} given)."));
                }

                var cost = values.Sum(v => _pointBuyCosts.GetValueOrDefault(v));
                if (cost > PointBuyBudget)
                {
                    errors.Add(Invalid("abilityScores.base", $"These scores cost {cost} points; point buy allows {PointBuyBudget}."));
                }

                break;

            case AbilityScoreMethod.Roll when scores.Rolled is null:
                errors.Add(new CharacterError("abilityScores.rolled", CharacterErrorCodes.ChoiceMissing, "Roll your ability scores first."));
                break;

            case AbilityScoreMethod.Roll when !SameValues(values, scores.Rolled):
                errors.Add(Invalid("abilityScores.base", $"Assign the rolled values ({string.Join(", ", scores.Rolled)}), each exactly once."));
                break;
        }

        return scores.Base;
    }

    /// <summary>
    /// Les valeurs finales. Une augmentation au-delà de son plafond est refusée à la validation du choix :
    /// le plafond appliqué ici ne joue que pour les bases hors règles d'un brouillon.
    /// </summary>
    public static Dictionary<Ability, int> Compute(
        IReadOnlyDictionary<Ability, int> baseScores,
        IEnumerable<AbilityIncrease> increases,
        IEnumerable<ModifierEffect> effects)
    {
        var scores = baseScores.ToDictionary(pair => pair.Key, pair => pair.Value);
        foreach (var increase in increases)
        {
            foreach (var (ability, points) in increase.Points)
            {
                scores[ability] = Math.Min(increase.Maximum, scores[ability] + points);
            }
        }

        foreach (var effect in effects)
        {
            if (AbilityOf(effect.Target) is { } ability)
            {
                scores[ability] = Math.Min(effect.Maximum ?? Maximum, scores[ability] + effect.Value);
            }
        }

        return scores;
    }

    /// <summary>« 13 → +1, 8 → −1 » : (score − 10) / 2 arrondi vers le bas, d'où la division entière sur un décalage positif.</summary>
    public static int Modifier(int score) => ((score + 10) / 2) - 10;

    public static Ability? AbilityOf(ModifierTarget target) => target switch
    {
        ModifierTarget.Strength => Ability.Strength,
        ModifierTarget.Dexterity => Ability.Dexterity,
        ModifierTarget.Constitution => Ability.Constitution,
        ModifierTarget.Intelligence => Ability.Intelligence,
        ModifierTarget.Wisdom => Ability.Wisdom,
        ModifierTarget.Charisma => Ability.Charisma,
        _ => null,
    };

    private static bool SameValues(IEnumerable<int> values, IEnumerable<int> expected) =>
        values.Order().SequenceEqual(expected.Order());

    private static CharacterError Invalid(string path, string message) =>
        new(path, CharacterErrorCodes.InvalidAbilityScores, message);
}
