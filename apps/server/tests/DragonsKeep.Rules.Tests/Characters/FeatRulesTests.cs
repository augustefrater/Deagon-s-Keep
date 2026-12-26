using DragonsKeep.Rules.Characters;
using DragonsKeep.Rules.Definitions;

namespace DragonsKeep.Rules.Tests.Characters;

/// <summary>
/// Les prérequis des dons, directement sur <see cref="FeatRules"/>. Prérequis du SRD 5.2.1 (chapitre « Feats ») :
/// Amélioration de caractéristiques « Level 4+ », Lutteur « Level 4+, Strength or Dexterity 13+ »,
/// Défense « Fighting Style Feature », Faveur du rappel des sorts « Level 19+, Spellcasting Feature ».
/// </summary>
public sealed class FeatRulesTests
{
    private static readonly Ruleset _ruleset = SrdRuleset.Value;

    [Theory]
    [InlineData(3, false)]
    [InlineData(4, true)]
    public void AbilityScoreImprovement_RequiresLevelFour(int level, bool allowed)
    {
        Assert.Equal(allowed, FeatRules.Unmet(Feat("ability-score-improvement"), Character("fighter", level)) is null);
    }

    [Theory]
    [InlineData("fighter", false)]
    [InlineData("wizard", true)]
    public void BoonOfSpellRecall_RequiresTheSpellcastingFeature(string @class, bool allowed)
    {
        var unmet = FeatRules.Unmet(Feat("boon-of-spell-recall"), Character(@class, 19));

        Assert.Equal(allowed, unmet is null);
    }

    [Theory]
    [InlineData("fighter", true)]
    [InlineData("wizard", false)]
    public void Defense_RequiresAFightingStyleChoiceInTheClass(string @class, bool allowed)
    {
        Assert.Equal(allowed, FeatRules.Unmet(Feat("defense"), Character(@class, 1)) is null);
    }

    [Fact]
    public void AbilityPrerequisite_IsNotJudgedWithoutScores()
    {
        // Valeurs de base manquantes : Lutteur reste proposé, l'erreur viendra quand les valeurs seront données.
        Assert.Null(FeatRules.Unmet(Feat("grappler"), Character("fighter", 4, scores: null)));
        Assert.NotNull(FeatRules.Unmet(Feat("grappler"), Character("fighter", 4, TestBuilds.Scores(12, 12, 15, 14, 13, 8))));
    }

    [Fact]
    public void Allowed_WithoutOptions_IsEveryFeatTheCharacterQualifiesFor()
    {
        // Un don au niveau 4 du guerrier : pas de faveur épique (niveau 19), mais les dons d'origine et de style de combat.
        var choice = new ChoiceDefinition { Key = "feat", Kind = ChoiceKind.Feat, Count = 1 };

        var allowed = FeatRules.Allowed(choice, Character("fighter", 4));

        Assert.Contains("alert", allowed);
        Assert.Contains("archery", allowed);
        Assert.Contains("grappler", allowed);
        Assert.DoesNotContain("boon-of-fate", allowed);
    }

    [Theory]
    [InlineData("cleric", true)]
    [InlineData("wizard", false)]
    public void MagicInitiate_TakenAgain_NeedsAnotherSpellList(string spellList, bool repeated)
    {
        var feat = Feat("magic-initiate");
        var taken = new TakenFeat("speciesChoices.originFeat", "human", 1, feat, new Dictionary<string, IReadOnlyList<string>> { ["spellList"] = ["cleric"] });

        var key = FeatRules.RepeatedChoice(feat, new Dictionary<string, IReadOnlyList<string>> { ["spellList"] = [spellList] }, [taken]);

        Assert.Equal(repeated ? "spellList" : null, key);
    }

    private static FeatDefinition Feat(string slug) => _ruleset.Feats[slug];

    private static FeatCharacter Character(string @class, int level, Dictionary<Ability, int>? scores = null) =>
        new(_ruleset, _ruleset.Classes[@class], level, scores, []);
}
