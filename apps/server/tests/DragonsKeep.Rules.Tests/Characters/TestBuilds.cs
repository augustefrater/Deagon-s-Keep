using System.Text.Json;
using DragonsKeep.Rules.Characters;
using DragonsKeep.Rules.Definitions;

namespace DragonsKeep.Rules.Tests.Characters;

/// <summary>Raccourcis pour écrire des builds de test lisibles.</summary>
internal static class TestBuilds
{
    /// <summary>La barde elfe acolyte de la section 4.3 du document.</summary>
    public static CharacterBuild ElfBard() => JsonSerializer.Deserialize<CharacterBuild>(BuildJsonTests.ElfBardBuild, RulesJson.Options)!;

    /// <summary>Un guerrier humain soldat au tableau standard, sans erreur de caractéristiques.</summary>
    public static CharacterBuild HumanFighter(int level = 1) => new()
    {
        Species = "human",
        Background = "soldier",
        BackgroundChoices = Choices(("abilityBonuses", new { str = 2, con = 1 })),
        AbilityScores = new AbilityScoresBuild
        {
            Method = AbilityScoreMethod.StandardArray,
            Base = Scores(str: 15, dex: 13, con: 14, @int: 8, wis: 12, cha: 10),
        },
        Classes = [Class("fighter", level)],
    };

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

    /// <summary>Des valeurs de choix telles que le JSON du build les porte.</summary>
    public static Dictionary<string, JsonElement> Choices(params (string Key, object Value)[] choices) =>
        choices.ToDictionary(c => c.Key, c => JsonSerializer.SerializeToElement(c.Value));

    public static CharacterEvaluation Evaluate(CharacterBuild build, CharacterState? state = null) =>
        CharacterEvaluator.Evaluate(build, state, SrdRuleset.Value);
}
