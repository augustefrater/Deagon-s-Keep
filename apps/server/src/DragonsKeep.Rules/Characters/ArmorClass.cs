using DragonsKeep.Rules.Definitions;

namespace DragonsKeep.Rules.Characters;

/// <summary>L'armure et le bouclier portés, lus dans l'inventaire (lignes equipped). Null : rien de tel n'est porté.</summary>
internal sealed record Equipment(ArmorProperties? Armor, ArmorProperties? Shield)
{
    public static readonly Equipment None = new(null, null);

    /// <summary>Au plus une armure et un bouclier : une deuxième pièce équipée est une erreur, et ne compte pas.</summary>
    public static Equipment Read(CharacterState? state, Ruleset ruleset, List<CharacterError> errors)
    {
        if (state is null)
        {
            return None;
        }

        ArmorProperties? armor = null;
        ArmorProperties? shield = null;
        for (var i = 0; i < state.Inventory.Count; i++)
        {
            var line = state.Inventory[i];
            if (!line.Equipped || !ruleset.Items.TryGetValue(line.Item, out var item) || item.Armor is not { } properties)
            {
                continue;
            }

            var isShield = properties.Category == ArmorCategory.Shield;
            if ((isShield ? shield : armor) is not null)
            {
                var message = isShield ? "Only one shield can be equipped." : "Only one armor can be worn.";
                errors.Add(new CharacterError($"state.inventory[{i}].equipped", CharacterErrorCodes.InvalidEquipment, message));
            }
            else if (isShield)
            {
                shield = properties;
            }
            else
            {
                armor = properties;
            }
        }

        return new Equipment(armor, shield);
    }
}

internal static class ArmorClass
{
    /// <summary>
    /// Avec une armure : sa CA de base, plus la Dextérité (plafonnée pour une armure intermédiaire, rien pour une
    /// lourde). Sans armure : 10 + Dextérité, ou la meilleure formule de Défense sans armure permise avec le
    /// bouclier porté (le moine n'en garde pas le bénéfice avec un bouclier). Puis le bouclier et les bonus.
    /// </summary>
    public static int Compute(Equipment equipment, IReadOnlyDictionary<Ability, int> modifiers, SheetEffects effects, int proficiencyBonus)
    {
        var dexterity = modifiers[Ability.Dexterity];
        int armorClass;
        if (equipment.Armor is { } armor)
        {
            armorClass = armor.ArmorClass + (armor.AddDexterity ? Math.Min(dexterity, armor.DexterityCap ?? dexterity) : 0);
        }
        else
        {
            armorClass = effects.UnarmoredArmorClasses
                .Where(formula => equipment.Shield is null || formula.ShieldAllowed)
                .Select(formula => formula.Base + formula.Abilities.Sum(ability => modifiers[ability]))
                .Append(10 + dexterity)
                .Max();
        }

        var armored = equipment.Armor is not null;
        return armorClass + (equipment.Shield?.ArmorClass ?? 0) + effects.Total(ModifierTarget.ArmorClass, proficiencyBonus, armored);
    }
}
