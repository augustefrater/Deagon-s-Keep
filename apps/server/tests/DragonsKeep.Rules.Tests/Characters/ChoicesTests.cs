using System.Text.Json;
using DragonsKeep.Rules.Characters;
using DragonsKeep.Rules.Definitions;
using static DragonsKeep.Rules.Tests.Characters.TestBuilds;

namespace DragonsKeep.Rules.Tests.Characters;

/// <summary>
/// Validation des choix contre ce que les données déclarent : nombre, options, prérequis des dons, répétition.
/// Les options attendues viennent du SRD 5.2.1 (listes de compétences des classes, dons d'origine…).
/// </summary>
public sealed class ChoicesTests
{
    [Fact]
    public void ReferenceBuilds_HaveNoError()
    {
        Assert.Empty(Evaluate(HumanFighter()).Errors);
        Assert.Empty(Evaluate(ElfBard()).Errors);
    }

    [Fact]
    public void ElfBard_GetsLineageTraitsAndTheBackgroundFeatWithItsFixedSpellList()
    {
        var choices = Resolve(ElfBard());

        Assert.Contains(choices.Features, f => f.Source == "high-elf");
        var magicInitiate = Assert.Single(choices.Feats);
        Assert.Equal(("magic-initiate", "acolyte"), (magicInitiate.Feat.Slug, magicInitiate.Source));
        Assert.Equal(["cleric"], magicInitiate.Choices["spellList"]);
        Assert.Equal(["guidance", "sacred-flame"], magicInitiate.Choices["cantrips"]);
        // Les sorts mineurs du barde ne sont pas déclarés : ils se déduisent de la colonne Cantrips (2 au niveau 1).
        Assert.Contains(choices.Choices, c => c.Path == "classes[0].levels[0].choices.cantrips" && c.Slugs.Count == 2);
    }

    [Fact]
    public void MissingClassSkills_OfferTheClassListWithoutTheBackgroundSkills()
    {
        var error = Assert.Single(Evaluate(HumanFighter().WithLevelChoice(1, "skills", null)).Errors);

        // Liste du guerrier, moins Athlétisme et Intimidation déjà données par le soldat.
        Assert.Equal(("classes[0].levels[0].choices.skills", CharacterErrorCodes.ChoiceMissing), (error.Path, error.Code));
        Assert.Equal(["acrobatics", "animal-handling", "history", "insight", "perception", "persuasion", "survival"], error.Options);
    }

    [Fact]
    public void SkillAlreadyProficient_IsRefused()
    {
        var error = Assert.Single(Evaluate(HumanFighter().WithLevelChoice(1, "skills", Slugs("athletics", "perception"))).Errors);

        Assert.Equal(("classes[0].levels[0].choices.skills[0]", CharacterErrorCodes.ChoiceInvalid), (error.Path, error.Code));
        Assert.Contains("Already proficient", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void SkillChosenTwiceAcrossSources_IsRefused()
    {
        // Discrétion déjà prise par la Polyvalence humaine : elle n'est plus proposée au guerrier.
        var errors = Evaluate(HumanFighter().WithLevelChoice(1, "skills", Slugs("acrobatics", "stealth"))).Errors;

        Assert.Equal("classes[0].levels[0].choices.skills[1]", Assert.Single(errors).Path);
    }

    [Fact]
    public void TooManySkills_AreRefused()
    {
        var error = Assert.Single(Evaluate(HumanFighter().WithLevelChoice(1, "skills", Slugs("acrobatics", "history", "insight"))).Errors);

        Assert.Equal(("classes[0].levels[0].choices.skills", CharacterErrorCodes.ChoiceInvalid), (error.Path, error.Code));
    }

    [Fact]
    public void UndeclaredChoice_IsRefused()
    {
        var build = HumanFighter() with { SpeciesChoices = HumanFighter().SpeciesChoices.With("lineage", "high-elf") };

        var error = Assert.Single(Evaluate(build).Errors);
        Assert.Equal(("speciesChoices.lineage", CharacterErrorCodes.ChoiceInvalid), (error.Path, error.Code));
    }

    [Fact]
    public void MissingHumanChoices_ListTheirOptions()
    {
        var errors = Evaluate(HumanFighter() with { SpeciesChoices = new Dictionary<string, JsonElement>() }).Errors;

        Assert.Equal(["speciesChoices.skills", "speciesChoices.originFeat", "speciesChoices.size"], errors.Select(e => e.Path));
        Assert.Equal(["alert", "magic-initiate", "savage-attacker", "skilled"], errors[1].Options);
        Assert.Equal(["medium", "small"], errors[2].Options);
    }

    [Fact]
    public void MissingTableChoices_AreDeducedFromTheClassTable()
    {
        // Le guerrier a 3 maîtrises d'armes au niveau 1 (colonne Weapon Mastery) : un choix que les données ne déclarent pas.
        var error = Assert.Single(Evaluate(HumanFighter().WithLevelChoice(1, "weaponMasteries", null)).Errors);

        Assert.Equal(("classes[0].levels[0].choices.weaponMasteries", CharacterErrorCodes.ChoiceMissing), (error.Path, error.Code));
        Assert.Contains("longsword", error.Options!);
    }

    [Fact]
    public void BackgroundFeatSpell_OutsideItsSpellList_IsRefused()
    {
        // Initié à la magie de l'acolyte : liste du clerc. Trait de feu est un sort mineur de magicien.
        var build = ElfBard();
        build = build with
        {
            BackgroundChoices = build.BackgroundChoices.With(
                "originFeat",
                new { choices = new { spellcastingAbility = "wis", cantrips = Slugs("guidance", "fire-bolt"), spell = "bless" } }),
        };

        var error = Assert.Single(Evaluate(build).Errors);
        Assert.Equal("backgroundChoices.originFeat.choices.cantrips[1]", error.Path);
        Assert.Contains("sacred-flame", error.Options!);
    }

    [Fact]
    public void BackgroundFixedChoice_CannotBeChosenAgain()
    {
        var build = ElfBard();
        build = build with
        {
            BackgroundChoices = build.BackgroundChoices.With(
                "originFeat",
                new { feat = "magic-initiate", choices = new { spellList = "wizard", spellcastingAbility = "wis", cantrips = Slugs("guidance", "sacred-flame"), spell = "bless" } }),
        };

        var error = Assert.Single(Evaluate(build).Errors);
        Assert.Equal(("backgroundChoices.originFeat.choices.spellList", CharacterErrorCodes.ChoiceInvalid), (error.Path, error.Code));
    }

    [Fact]
    public void MagicInitiateTwiceWithTheSameList_IsRefused()
    {
        // Humain acolyte : Initié à la magie (clerc) par l'humain, puis encore (clerc) par l'acolyte.
        var build = ElfBard() with
        {
            Species = "human",
            SpeciesChoices = Choices(
                ("skills", "stealth"),
                ("originFeat", new { feat = "magic-initiate", choices = new { spellList = "cleric", spellcastingAbility = "wis", cantrips = Slugs("light", "thaumaturgy"), spell = "cure-wounds" } }),
                ("size", "medium")),
        };

        var error = Assert.Single(Evaluate(build).Errors);
        Assert.Equal(("backgroundChoices.originFeat.choices.spellList", CharacterErrorCodes.ChoiceInvalid), (error.Path, error.Code));
    }

    [Fact]
    public void GrapplerWithoutStrengthOrDexterityThirteen_IsRefused()
    {
        // Base For 10, Dex 12 ; le soldat donne +2 Con et +1 For : For 11, Dex 12. Lutteur demande For ou Dex à 13.
        var build = HumanFighter() with
        {
            BackgroundChoices = Choices(("abilityBonuses", new { con = 2, str = 1 }), ("tools", "gaming-set-dice")),
            AbilityScores = new AbilityScoresBuild { Method = AbilityScoreMethod.StandardArray, Base = Scores(10, 12, 15, 14, 13, 8) },
        };
        build = build.ToFighterLevelFour(new { feat = "grappler", choices = new { abilityScores = new { str = 1 } } });

        var error = Assert.Single(Evaluate(build).Errors);
        Assert.Equal(("classes[0].levels[3].choices.feat.feat", CharacterErrorCodes.ChoiceInvalid), (error.Path, error.Code));
        Assert.Contains("str or dex 13", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("grappler", error.Options!);
        Assert.Contains("ability-score-improvement", error.Options!);
    }

    [Fact]
    public void NonRepeatableFeat_TakenTwice_IsRefused()
    {
        // Défense prise au niveau 1 comme style de combat, puis reprise au niveau 4.
        var build = HumanFighter().ToFighterLevelFour(new { feat = "defense" });

        var error = Assert.Single(Evaluate(build).Errors);
        Assert.Contains("only once", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AbilityScoreImprovement_RaisesScoresUpToTwenty()
    {
        // For 15 + 2 (soldat) = 17, puis +2 au niveau 4 = 19 ; un second +2 au niveau 6 dépasserait 20.
        var build = HumanFighter().ToFighterLevelFour(new { feat = "ability-score-improvement", choices = new { abilityScores = new { str = 2 } } });

        var evaluation = Evaluate(build);
        Assert.Empty(evaluation.Errors);
        Assert.Equal(19, evaluation.Sheet!.Abilities[Ability.Strength].Score);

        var tooHigh = build.WithLevels([], Choices(("feat", new { feat = "ability-score-improvement", choices = new { abilityScores = new { str = 2 } } })));
        var error = Assert.Single(Evaluate(tooHigh).Errors);
        Assert.Equal("classes[0].levels[5].choices.feat.choices.abilityScores.str", error.Path);
    }

    [Fact]
    public void Subclass_GrantsItsFeaturesFromLevelThree()
    {
        var build = HumanFighter().WithLevels([], Choices(("subclass", "champion")));

        var choices = Resolve(build);

        Assert.Contains(choices.Features, f => f.Source == "champion");
    }

    [Fact]
    public void Expertise_IsOnlyOfferedOnProficientSkills()
    {
        var build = ElfBard().WithLevels(Choices(("expertise", Slugs("performance", "athletics"))));

        var error = Assert.Single(Evaluate(build).Errors);
        Assert.Equal("classes[0].levels[1].choices.expertise[1]", error.Path);
        // Compétences de la barde : Perspicacité et Religion (acolyte), Perception (elfe), Tromperie, Représentation, Persuasion.
        Assert.Equal(["deception", "insight", "perception", "performance", "persuasion", "religion"], error.Options);
    }

    [Theory]
    [InlineData(new string[0], "languages", CharacterErrorCodes.ChoiceMissing)]
    [InlineData(new[] { "elvish", "abyssal" }, "languages[1]", CharacterErrorCodes.ChoiceInvalid)]
    [InlineData(new[] { "common", "elvish" }, "languages[0]", CharacterErrorCodes.ChoiceInvalid)]
    [InlineData(new[] { "elvish", "elvish" }, "languages[1]", CharacterErrorCodes.ChoiceInvalid)]
    public void Languages_AreTwoStandardLanguagesBesidesCommon(string[] languages, string path, string code)
    {
        var errors = Evaluate(HumanFighter() with { Languages = languages }).Errors;

        var error = errors[0];
        Assert.Equal((path, code), (error.Path, error.Code));
        Assert.DoesNotContain("common", error.Options ?? []);
    }

    private static CharacterChoices Resolve(CharacterBuild build)
    {
        var ruleset = SrdRuleset.Value;
        var errors = new List<CharacterError>();
        var choices = ChoiceResolver.Resolve(
            build,
            ruleset,
            ruleset.Species[build.Species!],
            ruleset.Backgrounds[build.Background!],
            ruleset.Classes[build.Classes[0].Class],
            build.Classes[0].Levels.Count,
            build.AbilityScores!.Base,
            errors);
        Assert.Empty(errors);
        return choices;
    }
}
