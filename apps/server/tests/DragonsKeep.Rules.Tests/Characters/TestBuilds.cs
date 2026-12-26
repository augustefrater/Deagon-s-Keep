using System.Text.Json;
using DragonsKeep.Rules.Characters;
using DragonsKeep.Rules.Definitions;

namespace DragonsKeep.Rules.Tests.Characters;

/// <summary>Raccourcis pour écrire des builds de test lisibles.</summary>
internal static class TestBuilds
{
    /// <summary>La barde elfe acolyte de la section 4.3 du document.</summary>
    public static CharacterBuild ElfBard() => JsonSerializer.Deserialize<CharacterBuild>(BuildJsonTests.ElfBardBuild, RulesJson.Options)!;

    /// <summary>
    /// Un guerrier humain soldat de niveau 1 sans aucune erreur : Polyvalence (Discrétion), don d'origine Vigilant,
    /// taille moyenne ; soldat (+2 For, +1 Con, un jeu de dés) ; guerrier (Perception et Survie, style Défense,
    /// 3 maîtrises d'armes). Athlétisme et Intimidation viennent du soldat.
    /// </summary>
    public static CharacterBuild HumanFighter() => new()
    {
        Species = "human",
        SpeciesChoices = Choices(("skills", Slugs("stealth")), ("originFeat", new { feat = "alert" }), ("size", "medium")),
        Background = "soldier",
        BackgroundChoices = Choices(("abilityBonuses", new { str = 2, con = 1 }), ("tools", "gaming-set-dice")),
        Languages = ["dwarvish", "elvish"],
        AbilityScores = new AbilityScoresBuild
        {
            Method = AbilityScoreMethod.StandardArray,
            Base = Scores(str: 15, dex: 13, con: 14, @int: 8, wis: 12, cha: 10),
        },
        Classes =
        [
            new ClassBuild
            {
                Class = "fighter",
                Levels =
                [
                    Level(1) with
                    {
                        Choices = Choices(
                            ("skills", Slugs("perception", "survival")),
                            ("fightingStyle", new { feat = "defense" }),
                            ("weaponMasteries", Slugs("longsword", "greatsword", "shortbow"))),
                    },
                ],
            },
        ],
    };

    /// <summary>Ajoute des niveaux de classe, chacun avec ses choix.</summary>
    public static CharacterBuild WithLevels(this CharacterBuild build, params Dictionary<string, JsonElement>[] levels)
    {
        var @class = build.Classes[0];
        var added = levels.Select((choices, i) => Level(@class.Levels.Count + i + 1) with { Choices = choices });
        return build with { Classes = [@class with { Levels = [.. @class.Levels, .. added] }] };
    }

    /// <summary>Remplace la classe par une autre, au niveau 1, avec ces choix.</summary>
    public static CharacterBuild WithClass(this CharacterBuild build, string @class, Dictionary<string, JsonElement> choices) =>
        build with { Classes = [new ClassBuild { Class = @class, Levels = [Level(1) with { Choices = choices }] }] };

    /// <summary>Remplace les sorts préparés et le grimoire de la classe.</summary>
    public static CharacterBuild WithSpells(this CharacterBuild build, IReadOnlyList<string> prepared, IReadOnlyList<string>? spellbook) =>
        build with { Classes = [build.Classes[0] with { PreparedSpells = prepared, Spellbook = spellbook }] };

    /// <summary>Remplace un choix d'un niveau de classe (1 pour le premier) ; null le retire.</summary>
    public static CharacterBuild WithLevelChoice(this CharacterBuild build, int level, string key, object? value)
    {
        var @class = build.Classes[0];
        var levels = @class.Levels.ToList();
        levels[level - 1] = levels[level - 1] with { Choices = levels[level - 1].Choices.With(key, value) };
        return build with { Classes = [@class with { Levels = levels }] };
    }

    /// <summary>Remplace les points de vie d'un niveau de classe (1 pour le premier).</summary>
    public static CharacterBuild WithHitPoints(this CharacterBuild build, int level, HitPointsBuild hitPoints)
    {
        var @class = build.Classes[0];
        var levels = @class.Levels.ToList();
        levels[level - 1] = levels[level - 1] with { HitPoints = hitPoints };
        return build with { Classes = [@class with { Levels = levels }] };
    }

    /// <summary>Une copie des choix où une valeur est remplacée ; null la retire. Les autres choix sont gardés.</summary>
    public static Dictionary<string, JsonElement> With(this IReadOnlyDictionary<string, JsonElement> choices, string key, object? value)
    {
        var copy = choices.ToDictionary(c => c.Key, c => c.Value);
        if (value is null)
        {
            copy.Remove(key);
        }
        else
        {
            copy[key] = JsonSerializer.SerializeToElement(value);
        }

        return copy;
    }

    /// <summary>
    /// Mène le guerrier au niveau 4 : Champion au niveau 3, puis au niveau 4 le don donné et une 4e maîtrise d'armes
    /// (la colonne Weapon Mastery passe de 3 à 4).
    /// </summary>
    public static CharacterBuild ToFighterLevelFour(this CharacterBuild build, object feat) =>
        build.WithLevels([], Choices(("subclass", "champion")), Choices(("feat", feat), ("weaponMasteries", Slugs("rapier"))));

    public static ClassBuild Class(string slug, int level) => new()
    {
        Class = slug,
        Levels = [.. Enumerable.Range(1, level).Select(Level)],
    };

    public static ClassLevelBuild Level(int level) => new()
    {
        Level = level,
        HitPoints = new HitPointsBuild { Method = level == 1 ? HitPointsMethod.Max : HitPointsMethod.Average },
    };

    public static Dictionary<Ability, int> Scores(int str, int dex, int con, int @int, int wis, int cha) => new()
    {
        [Ability.Strength] = str,
        [Ability.Dexterity] = dex,
        [Ability.Constitution] = con,
        [Ability.Intelligence] = @int,
        [Ability.Wisdom] = wis,
        [Ability.Charisma] = cha,
    };

    /// <summary>Une liste de slugs pour une valeur de choix (évite un tableau littéral à chaque appel, CA1861).</summary>
    public static string[] Slugs(params string[] slugs) => slugs;

    /// <summary>Des valeurs de choix telles que le JSON du build les porte.</summary>
    public static Dictionary<string, JsonElement> Choices(params (string Key, object Value)[] choices) =>
        choices.ToDictionary(c => c.Key, c => JsonSerializer.SerializeToElement(c.Value));

    public static CharacterEvaluation Evaluate(CharacterBuild build, CharacterState? state = null) =>
        CharacterEvaluator.Evaluate(build, state, SrdRuleset.Value);
}
