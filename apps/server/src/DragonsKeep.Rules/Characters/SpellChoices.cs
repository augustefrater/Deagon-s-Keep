using DragonsKeep.Rules.Definitions;

namespace DragonsKeep.Rules.Characters;

/// <summary>
/// Les sorts préparés et le grimoire de la classe. Les sorts mineurs sont des choix de niveau (validés avec les
/// autres choix) ; les sorts accordés par les capacités ne sont ni préparés ni dans le grimoire.
/// </summary>
internal static class SpellChoices
{
    /// <summary>Le grimoire du magicien : 6 sorts de niveau 1 au niveau 1, puis 2 de plus à chaque niveau.</summary>
    public static int SpellbookSize(int level) => 6 + (2 * (level - 1));

    /// <summary>Le plus haut niveau de sort pour lequel la classe a des emplacements à ce niveau (0 : aucun).</summary>
    public static int HighestSlotLevel(ClassLevelDefinition row)
    {
        for (var spellLevel = row.SpellSlots.Count; spellLevel > 0; spellLevel--)
        {
            if (row.SpellSlots[spellLevel - 1] > 0)
            {
                return spellLevel;
            }
        }

        return 0;
    }

    public static void Check(ClassBuild build, ClassDefinition @class, int level, string path, Ruleset ruleset, List<CharacterError> errors)
    {
        if (@class.Spellcasting is not { } spellcasting)
        {
            if (build.PreparedSpells.Count > 0)
            {
                errors.Add(new CharacterError($"{path}.preparedSpells", CharacterErrorCodes.ChoiceInvalid, $"{@class.Name} does not prepare spells."));
            }

            CheckNoSpellbook(build, @class, path, errors);
            return;
        }

        var row = @class.Levels[level - 1];
        var highest = HighestSlotLevel(row);
        var classSpells = ruleset.Spells.Values
            .Where(s => s.Level >= 1 && s.Level <= highest && s.Classes.Contains(@class.Slug))
            .Select(s => s.Slug)
            .ToHashSet(StringComparer.Ordinal);

        if (spellcasting.UsesSpellbook)
        {
            var spellbook = build.Spellbook ?? [];
            CheckSpells(spellbook, $"{path}.spellbook", classSpells, highest, ruleset, $"the {@class.Name} spell list", errors);
            var size = SpellbookSize(level);
            if (spellbook.Count < size)
            {
                errors.Add(new CharacterError($"{path}.spellbook", CharacterErrorCodes.ChoiceMissing, $"Your spellbook holds {size} spells at level {level}.", Sorted(classSpells.Except(spellbook))));
            }
            else if (spellbook.Count > size)
            {
                errors.Add(new CharacterError($"{path}.spellbook", CharacterErrorCodes.ChoiceInvalid, $"Your spellbook holds {size} spells at level {level}."));
            }

            // Le magicien prépare ses sorts depuis son grimoire, pas depuis toute la liste de sa classe.
            classSpells.IntersectWith(spellbook);
        }
        else
        {
            CheckNoSpellbook(build, @class, path, errors);
        }

        var allowedSource = spellcasting.UsesSpellbook ? "your spellbook" : $"the {@class.Name} spell list";
        CheckSpells(build.PreparedSpells, $"{path}.preparedSpells", classSpells, highest, ruleset, allowedSource, errors);
        if (build.PreparedSpells.Count > (row.PreparedSpells ?? 0))
        {
            errors.Add(new CharacterError($"{path}.preparedSpells", CharacterErrorCodes.ChoiceInvalid, $"Prepare at most {row.PreparedSpells ?? 0} spells at level {level}."));
        }
    }

    /// <summary>
    /// Chaque sort : pas en double, pas un sort mineur, d'un niveau pour lequel le personnage a des emplacements,
    /// dans la liste permise (allowed : les sorts de ces niveaux). Un slug inconnu est déjà signalé par la
    /// vérification des références.
    /// </summary>
    private static void CheckSpells(
        IReadOnlyList<string> spells,
        string path,
        HashSet<string> allowed,
        int highest,
        Ruleset ruleset,
        string allowedSource,
        List<CharacterError> errors)
    {
        for (var i = 0; i < spells.Count; i++)
        {
            if (!ruleset.Spells.TryGetValue(spells[i], out var spell))
            {
                continue;
            }

            var reason = spells.Take(i).Contains(spell.Slug) ? $"'{spell.Slug}' is listed twice."
                : spell.Level == 0 ? $"'{spell.Slug}' is a cantrip: cantrips are level choices."
                : spell.Level > highest ? $"You have no level {spell.Level} spell slots yet."
                : !allowed.Contains(spell.Slug) ? $"'{spell.Slug}' is not in {allowedSource}."
                : null;
            if (reason is not null)
            {
                errors.Add(new CharacterError($"{path}[{i}]", CharacterErrorCodes.ChoiceInvalid, reason, Sorted(allowed)));
            }
        }
    }

    private static void CheckNoSpellbook(ClassBuild build, ClassDefinition @class, string path, List<CharacterError> errors)
    {
        if (build.Spellbook is not null)
        {
            errors.Add(new CharacterError($"{path}.spellbook", CharacterErrorCodes.ChoiceInvalid, $"{@class.Name} has no spellbook."));
        }
    }

    private static List<string> Sorted(IEnumerable<string> slugs) => [.. slugs.Order(StringComparer.Ordinal)];
}
