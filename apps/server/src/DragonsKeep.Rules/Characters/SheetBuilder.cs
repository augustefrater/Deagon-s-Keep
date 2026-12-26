using DragonsKeep.Rules.Definitions;

namespace DragonsKeep.Rules.Characters;

/// <summary>
/// Assemble la fiche à partir des choix validés, des effets des capacités accordées et de l'état (PV courants,
/// équipement). Les règles de calcul vivent dans <see cref="AbilityScores"/>, <see cref="HitPoints"/> et
/// <see cref="ArmorClass"/> et <see cref="Spellcasting"/> ; ici, seulement leur assemblage et les valeurs d'une ligne.
/// </summary>
internal static class SheetBuilder
{
    private const string PerceptionSkill = "perception";

    /// <summary>Une armure dont la Force requise n'est pas atteinte réduit la vitesse de 10 pieds.</summary>
    private const int HeavyArmorSpeedPenalty = 10;

    public static CharacterSheet Build(
        SpeciesDefinition species,
        ClassDefinition @class,
        ClassBuild classBuild,
        IReadOnlyDictionary<Ability, int> baseScores,
        CharacterChoices choices,
        CharacterState? state,
        Equipment equipment,
        Ruleset ruleset)
    {
        var level = classBuild.Levels.Count;
        var proficiencyBonus = CharacterEvaluator.ProficiencyBonus(level);
        var effects = SheetEffects.Collect(choices.Features.Select(f => f.Feature));
        var scores = AbilityScores.Compute(baseScores, choices.Increases, effects.Modifiers);
        var modifiers = scores.ToDictionary(pair => pair.Key, pair => AbilityScores.Modifier(pair.Value));
        var armored = equipment.Armor is not null;

        // Jets de sauvegarde maîtrisés : ceux de la classe (la première, en multiclassage), plus les effets.
        var savingThrows = @class.SavingThrows
            .Concat(effects.Proficiencies.Where(e => e.Kind == ProficiencyKind.SavingThrow).Select(e => AbilityCodes.Parse(e.Slug)))
            .ToHashSet();

        var skills = ruleset.Skills.Values
            .OrderBy(skill => skill.Slug, StringComparer.Ordinal)
            .Select(skill => Skill(skill, modifiers[skill.Ability], choices, proficiencyBonus))
            .ToList();

        var speedPenalty = equipment.Armor?.StrengthRequired > scores[Ability.Strength] ? HeavyArmorSpeedPenalty : 0;
        var hitPointBonus = effects.Total(ModifierTarget.HitPointsPerLevel, proficiencyBonus, armored);

        return new CharacterSheet
        {
            Level = level,
            ProficiencyBonus = proficiencyBonus,
            Abilities = scores.ToDictionary(
                pair => pair.Key,
                pair =>
                {
                    var proficient = savingThrows.Contains(pair.Key);
                    var modifier = modifiers[pair.Key];
                    return new AbilitySheet(pair.Value, modifier, modifier + (proficient ? proficiencyBonus : 0), proficient);
                }),
            Skills = skills,
            PassivePerception = 10 + (skills.Find(s => s.Slug == PerceptionSkill)?.Bonus ?? modifiers[Ability.Wisdom]),
            ArmorClass = ArmorClass.Compute(equipment, modifiers, effects, proficiencyBonus),
            Initiative = modifiers[Ability.Dexterity] + effects.Total(ModifierTarget.Initiative, proficiencyBonus, armored),
            Speed = species.Speed + effects.Total(ModifierTarget.Speed, proficiencyBonus, armored) - speedPenalty,
            Size = Size(species, choices),
            HitPoints = new HitPointsSheet(
                HitPoints.Maximum(classBuild.Levels, @class.HitDie, modifiers[Ability.Constitution], hitPointBonus),
                state?.Hp.Current,
                state?.Hp.Temporary),
            HitPointDice = new HitPointDiceSheet(@class.HitDie, level, state?.HitPointDiceUsed),
            Proficiencies = new ProficienciesSheet(Sorted(choices.Armor), Sorted(choices.Weapons), Sorted(choices.Tools), Sorted(choices.Languages)),
            WeaponMasteries = Sorted(choices.WeaponMasteries),
            Spellcasting = Spellcasting.Sources(@class, classBuild, species, choices, modifiers, proficiencyBonus, ruleset),
            SpellSlots = Spellcasting.Slots(@class, level, state),
            Feats = [.. choices.Feats.Select(taken => new FeatSheet(taken.Feat.Slug, taken.Feat.Name, taken.Source))],
            Features = [.. choices.Features.Select(granted => new FeatureSheet(granted.Feature.Slug, granted.Feature.Name, granted.Source, Applied(granted.Feature)))],
            Conditions = state?.Conditions,
        };
    }

    /// <summary>Une capacité est appliquée si le moteur connaît ce qu'elle fait : des effets, ou des sorts accordés.</summary>
    private static bool Applied(FeatureDefinition feature) => feature.Effects.Count > 0 || feature.Spells.Count > 0;

    private static SkillSheet Skill(SkillDefinition skill, int abilityModifier, CharacterChoices choices, int proficiencyBonus)
    {
        var expertise = choices.Expertise.Contains(skill.Slug);
        var proficient = expertise || choices.Skills.Contains(skill.Slug);
        var bonus = abilityModifier + (expertise ? 2 * proficiencyBonus : proficient ? proficiencyBonus : 0);
        return new SkillSheet(skill.Slug, bonus, proficient, expertise);
    }

    /// <summary>La taille unique de l'espèce, ou celle choisie ; null tant qu'elle n'est pas choisie.</summary>
    private static CreatureSize? Size(SpeciesDefinition species, CharacterChoices choices)
    {
        if (species.Sizes.Count == 1)
        {
            return species.Sizes[0];
        }

        var chosen = choices.Choices.Find(c => c.Definition.Kind == ChoiceKind.Size);
        return chosen is null ? null : Enum.Parse<CreatureSize>(chosen.Slugs[0], ignoreCase: true);
    }

    private static List<string> Sorted(IEnumerable<string> slugs) => [.. slugs.Order(StringComparer.Ordinal)];
}
