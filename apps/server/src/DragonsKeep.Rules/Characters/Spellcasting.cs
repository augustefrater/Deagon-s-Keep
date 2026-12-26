using DragonsKeep.Rules.Definitions;

namespace DragonsKeep.Rules.Characters;

/// <summary>
/// L'incantation, une entrée par source, chacune avec sa caractéristique (en 5.2, la barde de l'exemple lance
/// ses sorts de barde avec le Charisme, ceux d'Initié à la magie avec la Sagesse) :
/// la classe (sorts mineurs choisis, sorts préparés, sorts de sous-classe toujours préparés) ;
/// l'espèce et sa lignée (caractéristique choisie pour l'espèce) ; chaque don qui fait choisir une caractéristique
/// d'incantation. Un sort accordé arrive à son niveau (lignée des hauts-elfes : 1, 3, 5).
/// </summary>
internal static class Spellcasting
{
    public static List<SpellcastingSheet> Sources(
        ClassDefinition @class,
        ClassBuild classBuild,
        SpeciesDefinition species,
        CharacterChoices choices,
        IReadOnlyDictionary<Ability, int> modifiers,
        int proficiencyBonus,
        Ruleset ruleset)
    {
        var level = classBuild.Levels.Count;
        var sources = new List<SpellcastingSheet>();
        SpellcastingSheet Entry(string source, Ability ability, IEnumerable<string> cantrips, IEnumerable<string> spells, IEnumerable<GrantedFeature> granted)
        {
            var grantedSpells = granted.SelectMany(g => g.Feature.Spells).Where(s => s.Level <= level).Select(s => ruleset.Spells[s.Spell]).ToList();
            var modifier = modifiers[ability];
            return new SpellcastingSheet(
                source,
                ability,
                SaveDc: 8 + proficiencyBonus + modifier,
                AttackBonus: proficiencyBonus + modifier,
                [.. cantrips.Concat(grantedSpells.Where(s => s.Level == 0).Select(s => s.Slug)).Distinct()],
                [.. spells.Concat(grantedSpells.Where(s => s.Level > 0).Select(s => s.Slug)).Distinct()]);
        }

        var granted = choices.Features.Where(f => f.Feature.Spells.Count > 0).ToList();

        if (@class.Spellcasting is { } spellcasting)
        {
            var classSources = choices.Choices.Where(c => c.Definition.Kind == ChoiceKind.Subclass).Select(c => c.Slugs[0]).Append(@class.Slug).ToHashSet(StringComparer.Ordinal);
            var cantrips = choices.Choices.Where(c => c.Definition.Kind == ChoiceKind.Cantrip && classSources.Contains(c.Source)).SelectMany(c => c.Slugs);
            var prepared = classBuild.PreparedSpells.Where(ruleset.Spells.ContainsKey);
            sources.Add(Entry(@class.Slug, spellcasting.Ability, cantrips, prepared, granted.Where(g => classSources.Contains(g.Source))));
        }

        // Les traits de l'espèce et de sa lignée utilisent la caractéristique choisie pour l'espèce
        // (Présence d'outre-monde du tieffelin : celle de son héritage fiélon).
        var speciesAbility = choices.Choices.Find(c => c.Definition.Kind == ChoiceKind.SpellcastingAbility && c.Source == species.Slug);
        if (speciesAbility is not null)
        {
            var speciesSources = choices.Choices.Where(c => c.Definition.Kind == ChoiceKind.Lineage).Select(c => c.Slugs[0]).Append(species.Slug).ToHashSet(StringComparer.Ordinal);
            foreach (var source in granted.Where(g => speciesSources.Contains(g.Source)).GroupBy(g => g.Source))
            {
                sources.Add(Entry(source.Key, AbilityCodes.Parse(speciesAbility.Slugs[0]), [], [], source));
            }
        }

        // Un don d'incantation (Initié à la magie) : sa caractéristique, ses sorts mineurs et ses sorts sont ses choix.
        foreach (var taken in choices.Feats)
        {
            IEnumerable<string> Chosen(ChoiceKind kind) =>
                taken.Feat.Choices.Where(c => c.Kind == kind).SelectMany(c => taken.Choices.GetValueOrDefault(c.Key) ?? []);

            if (Chosen(ChoiceKind.SpellcastingAbility).FirstOrDefault() is { } ability)
            {
                sources.Add(Entry(taken.Feat.Slug, AbilityCodes.Parse(ability), Chosen(ChoiceKind.Cantrip), Chosen(ChoiceKind.Spell), []));
            }
        }

        return sources;
    }

    /// <summary>Les emplacements de la classe à ce niveau (magie de pacte comprise), avec ceux dépensés selon l'état.</summary>
    public static List<SpellSlotSheet> Slots(ClassDefinition @class, int level, CharacterState? state)
    {
        var row = @class.Levels[level - 1];
        return [.. row.SpellSlots
            .Select((max, index) => new SpellSlotSheet(index + 1, max, state is null ? null : state.SpellSlotsUsed.GetValueOrDefault(index + 1)))
            .Where(slot => slot.Max > 0)];
    }
}
