using DragonsKeep.Rules.Characters;
using DragonsKeep.Rules.Definitions;
using static DragonsKeep.Rules.Tests.Characters.TestBuilds;

namespace DragonsKeep.Rules.Tests.Characters;

/// <summary>
/// Caractéristiques, modificateurs, bonus de maîtrise et sauvegardes. Valeurs du SRD 5.2.1, chapitre
/// « Character Creation », étape 3 (méthodes, coûts de l'achat de points) et table « Character Advancement ».
/// </summary>
public sealed class AbilityScoresTests
{
    [Fact]
    public void ElfBard_PointBuyPlusBackgroundBonuses()
    {
        // Achat de points : 8 (0) + 14 (7) + 13 (5) + 12 (4) + 10 (2) + 15 (9) = 27 points, tout le budget.
        // Acolyte : +2 Charisme, +1 Sagesse. Barde : maîtrise des sauvegardes de Dextérité et de Charisme.
        var evaluation = Evaluate(ElfBard());

        Assert.Empty(evaluation.Errors);
        var sheet = evaluation.Sheet!;
        Assert.Equal((1, 2), (sheet.Level, sheet.ProficiencyBonus));
        Assert.Equal(new AbilitySheet(17, 3, 5, true), sheet.Abilities[Ability.Charisma]);      // 15 + 2
        Assert.Equal(new AbilitySheet(11, 0, 0, false), sheet.Abilities[Ability.Wisdom]);       // 10 + 1
        Assert.Equal(new AbilitySheet(14, 2, 4, true), sheet.Abilities[Ability.Dexterity]);
        Assert.Equal(new AbilitySheet(8, -1, -1, false), sheet.Abilities[Ability.Strength]);
    }

    [Fact]
    public void StandardArray_UsedTwice_IsRefused()
    {
        var build = HumanFighter() with
        {
            AbilityScores = new AbilityScoresBuild { Method = AbilityScoreMethod.StandardArray, Base = Scores(15, 15, 13, 12, 10, 8) },
        };

        var error = Assert.Single(Evaluate(build).Errors);
        Assert.Equal(("abilityScores.base", CharacterErrorCodes.InvalidAbilityScores), (error.Path, error.Code));
    }

    [Fact]
    public void PointBuy_OverBudget_IsRefused()
    {
        // 9 + 9 + 9 + 2 + 0 + 0 = 29 points.
        var build = HumanFighter() with
        {
            AbilityScores = new AbilityScoresBuild { Method = AbilityScoreMethod.PointBuy, Base = Scores(15, 15, 15, 10, 8, 8) },
        };

        var evaluation = Evaluate(build);

        var error = Assert.Single(evaluation.Errors);
        Assert.Contains("29 points", error.Message, StringComparison.Ordinal);
        // La fiche reste calculée : un brouillon montre l'effet de ses valeurs, même fausses.
        Assert.NotNull(evaluation.Sheet);
    }

    [Fact]
    public void PointBuy_ScoreAboveFifteen_IsRefused()
    {
        var build = HumanFighter() with
        {
            AbilityScores = new AbilityScoresBuild { Method = AbilityScoreMethod.PointBuy, Base = Scores(16, 8, 8, 8, 8, 8) },
        };

        Assert.Equal("abilityScores.base.str", Assert.Single(Evaluate(build).Errors).Path);
    }

    [Fact]
    public void Roll_WithoutRolledValues_AsksToRollFirst()
    {
        var build = HumanFighter() with
        {
            AbilityScores = new AbilityScoresBuild { Method = AbilityScoreMethod.Roll, Base = Scores(15, 14, 13, 12, 10, 8) },
        };

        var error = Assert.Single(Evaluate(build).Errors);
        Assert.Equal(("abilityScores.rolled", CharacterErrorCodes.ChoiceMissing), (error.Path, error.Code));
    }

    [Theory]
    [InlineData(new[] { 17, 9, 12, 14, 10, 6 }, true)]
    [InlineData(new[] { 17, 9, 12, 14, 10, 10 }, false)]
    public void Roll_BaseMustBeAPermutationOfRolledValues(int[] values, bool valid)
    {
        var build = HumanFighter() with
        {
            AbilityScores = new AbilityScoresBuild
            {
                Method = AbilityScoreMethod.Roll,
                Rolled = [6, 10, 12, 14, 17, 9],
                Base = Scores(values[0], values[1], values[2], values[3], values[4], values[5]),
            },
        };

        Assert.Equal(valid, Evaluate(build).Errors.Count == 0);
    }

    [Fact]
    public void MissingBaseScores_ListTheAbilitiesLeftAndGiveNoSheet()
    {
        var build = HumanFighter() with
        {
            AbilityScores = new AbilityScoresBuild
            {
                Method = AbilityScoreMethod.StandardArray,
                Base = new Dictionary<Ability, int> { [Ability.Strength] = 15, [Ability.Dexterity] = 14 },
            },
        };

        var evaluation = Evaluate(build);

        var error = Assert.Single(evaluation.Errors);
        Assert.Equal(("abilityScores.base", CharacterErrorCodes.ChoiceMissing), (error.Path, error.Code));
        Assert.Equal(["con", "int", "wis", "cha"], error.Options);
        Assert.Null(evaluation.Sheet);
    }

    [Theory]
    [InlineData("""{ "str": 2, "con": 1 }""", null, null)]                       // +2/+1
    [InlineData("""{ "str": 1, "dex": 1, "con": 1 }""", null, null)]             // +1/+1/+1
    [InlineData("""{ "str": 1, "con": 1 }""", "", "choice_missing")]             // un point à répartir
    [InlineData("""{ "str": 2, "con": 2 }""", "", "choice_invalid")]             // +2/+2
    [InlineData("""{ "str": 3 }""", ".str", "choice_invalid")]                   // plus de 2 sur une caractéristique
    [InlineData("""{ "str": 2, "wis": 1 }""", ".wis", "choice_invalid")]         // le soldat ne liste pas la Sagesse
    [InlineData("""["str", "con"]""", "", "choice_invalid")]                     // mauvaise forme
    public void BackgroundBonuses_FollowTheTwoPlusOneOrThreeTimesOneRule(string bonuses, string? pathSuffix, string? code)
    {
        var build = HumanFighter() with
        {
            BackgroundChoices = new Dictionary<string, System.Text.Json.JsonElement>
            {
                ["abilityBonuses"] = System.Text.Json.JsonDocument.Parse(bonuses).RootElement,
            },
        };

        var errors = Evaluate(build).Errors;

        if (code is null)
        {
            Assert.Empty(errors);
        }
        else
        {
            var error = Assert.Single(errors);
            Assert.Equal(($"backgroundChoices.abilityBonuses{pathSuffix}", code), (error.Path, error.Code));
            Assert.Equal(["str", "dex", "con"], error.Options);
        }
    }

    [Fact]
    public void BackgroundBonuses_Missing_OfferTheBackgroundAbilities()
    {
        var error = Assert.Single(Evaluate(HumanFighter() with { BackgroundChoices = new Dictionary<string, System.Text.Json.JsonElement>() }).Errors);

        Assert.Equal(("backgroundChoices.abilityBonuses", CharacterErrorCodes.ChoiceMissing), (error.Path, error.Code));
        Assert.Equal(["str", "dex", "con"], error.Options);
    }

    [Fact]
    public void BarbarianLevelTwenty_PrimalChampionRaisesStrengthAndConstitutionUpToTwentyFive()
    {
        // Soldat (+2 For, +1 Con) : For 15 + 2 = 17, Con 14 + 1 = 15 ; Champion primitif : +4 chacune → 21 et 19.
        var build = HumanFighter() with { Classes = [Class("barbarian", 20)] };

        var sheet = Evaluate(build).Sheet!;

        Assert.Equal((21, 5), (sheet.Abilities[Ability.Strength].Score, sheet.Abilities[Ability.Strength].Modifier));
        Assert.Equal(19, sheet.Abilities[Ability.Constitution].Score);
        Assert.Equal(6, sheet.ProficiencyBonus);
        // Barbare : sauvegardes de Force et de Constitution.
        Assert.Equal(5 + 6, sheet.Abilities[Ability.Strength].SavingThrow);
    }

    [Theory]
    [InlineData(1, -5)]
    [InlineData(8, -1)]
    [InlineData(9, -1)]
    [InlineData(10, 0)]
    [InlineData(11, 0)]
    [InlineData(15, 2)]
    [InlineData(20, 5)]
    [InlineData(30, 10)]
    public void Modifier_IsHalfTheDistanceToTenRoundedDown(int score, int modifier)
    {
        // Table « Ability Scores and Modifiers » du SRD : 1 → −5, 8-9 → −1, 10-11 → +0… 30 → +10.
        Assert.Equal(modifier, AbilityScores.Modifier(score));
    }

    [Theory]
    [InlineData(1, 2)]
    [InlineData(4, 2)]
    [InlineData(5, 3)]
    [InlineData(8, 3)]
    [InlineData(9, 4)]
    [InlineData(13, 5)]
    [InlineData(17, 6)]
    [InlineData(20, 6)]
    public void ProficiencyBonus_FollowsTheAdvancementTable(int level, int bonus)
    {
        Assert.Equal(bonus, CharacterEvaluator.ProficiencyBonus(level));
    }
}
