using System.Diagnostics;
using DragonsKeep.Rules.Definitions;

namespace DragonsKeep.Rules.Characters;

/// <summary>
/// Les effets des capacités accordées, rangés par type. C'est le seul endroit qui distingue les types
/// d'effets : un type ajouté à <see cref="EffectDefinition"/> fait échouer le switch tant qu'il n'est pas traité.
/// </summary>
internal sealed class SheetEffects
{
    public List<ModifierEffect> Modifiers { get; } = [];

    public List<ProficiencyEffect> Proficiencies { get; } = [];

    public List<UnarmoredArmorClassEffect> UnarmoredArmorClasses { get; } = [];

    public static SheetEffects Collect(IEnumerable<FeatureDefinition> features)
    {
        var effects = new SheetEffects();
        foreach (var effect in features.SelectMany(f => f.Effects))
        {
            switch (effect)
            {
                case ModifierEffect modifier:
                    effects.Modifiers.Add(modifier);
                    break;
                case ProficiencyEffect proficiency:
                    effects.Proficiencies.Add(proficiency);
                    break;
                case UnarmoredArmorClassEffect unarmored:
                    effects.UnarmoredArmorClasses.Add(unarmored);
                    break;
                default:
                    throw new UnreachableException($"Effect type {effect.GetType().Name} is not handled by the sheet.");
            }
        }

        return effects;
    }

    /// <summary>
    /// La somme des bonus à une valeur de la fiche. Un bonus conditionnel ne compte que si sa condition est
    /// remplie : « armored » quand une armure est portée (un bouclier n'est pas une armure), « unarmored » sinon.
    /// </summary>
    public int Total(ModifierTarget target, int proficiencyBonus, bool armored) =>
        Modifiers
            .Where(m => m.Target == target)
            .Where(m => m.When is null || (m.When == ModifierCondition.Armored) == armored)
            .Sum(m => m.Value + (m.AddProficiencyBonus ? proficiencyBonus : 0));
}
