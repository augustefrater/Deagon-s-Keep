using System.Text.Json;
using DragonsKeep.Rules.Characters;

namespace DragonsKeep.Rules.Tests.Characters;

/// <summary>Le squelette du moteur : version du format, références et structure du build.</summary>
public sealed class CharacterEvaluatorTests
{
    [Fact]
    public void EmptyBuild_ListsTheChoicesToMakeWithTheirOptions()
    {
        var errors = Evaluate(new CharacterBuild());

        Assert.Equal(["species", "background", "abilityScores", "classes"], errors.Select(e => e.Path));
        Assert.All(errors, e => Assert.Equal(CharacterErrorCodes.ChoiceMissing, e.Code));
        Assert.Equal(9, errors[0].Options!.Count);
        Assert.Equal(["acolyte", "criminal", "sage", "soldier"], errors[1].Options);
        Assert.Null(errors[2].Options);
        Assert.Contains("bard", errors[3].Options!);
        Assert.Equal(12, errors[3].Options!.Count);
    }

    [Fact]
    public void DocumentExample_HasNoReferenceError()
    {
        var build = JsonSerializer.Deserialize<CharacterBuild>(BuildJsonTests.ElfBardBuild, RulesJson.Options)!;

        Assert.Empty(Evaluate(build));
    }

    [Fact]
    public void UnknownSlugs_AreReportedWhereTheyAre()
    {
        var build = new CharacterBuild
        {
            Species = "elff",
            Background = "acolyte",
            AbilityScores = new AbilityScoresBuild { Method = AbilityScoreMethod.StandardArray },
            Languages = ["elvish", "klingon"],
            Classes = [new ClassBuild { Class = "wizard", Spellbook = ["magic-missile", "fireballl"], Levels = [Level(1)] }],
        };
        var state = new CharacterState
        {
            Hp = new HitPointsState { Current = 6 },
            Inventory = [new InventoryLine { Id = Guid.CreateVersion7(), Item = "lightsaber", Quantity = 1 }],
        };

        var errors = Evaluate(build, state);

        Assert.Equal(
            ["species", "languages[1]", "classes[0].spellbook[1]", "state.inventory[0].item"],
            errors.Select(e => e.Path));
        Assert.All(errors, e => Assert.Equal(CharacterErrorCodes.UnknownReference, e.Code));
        Assert.Contains("'klingon'", errors[1].Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TwoClasses_AreRefused()
    {
        var errors = Evaluate(Complete() with
        {
            Classes = [new ClassBuild { Class = "fighter", Levels = [Level(1)] }, new ClassBuild { Class = "wizard", Levels = [Level(1)] }],
        });

        Assert.Equal(CharacterErrorCodes.MulticlassNotSupported, Assert.Single(errors).Code);
    }

    [Theory]
    [InlineData(new[] { 1, 3 })]
    [InlineData(new[] { 2 })]
    [InlineData(new[] { 1, 1 })]
    public void LevelsOutOfSequence_AreRefused(int[] levels)
    {
        var errors = Evaluate(Complete() with
        {
            Classes = [new ClassBuild { Class = "fighter", Levels = [.. levels.Select(Level)] }],
        });

        var error = Assert.Single(errors);
        Assert.Equal(("classes[0].levels", CharacterErrorCodes.InvalidLevels), (error.Path, error.Code));
    }

    [Fact]
    public void MoreThanTwentyLevels_AreRefused()
    {
        var errors = Evaluate(Complete() with
        {
            Classes = [new ClassBuild { Class = "fighter", Levels = [.. Enumerable.Range(1, 21).Select(Level)] }],
        });

        Assert.Equal(CharacterErrorCodes.InvalidLevels, Assert.Single(errors).Code);
    }

    [Fact]
    public void NewerSchemaVersion_StopsTheEvaluation()
    {
        // Rien d'autre n'est vérifié : un format inconnu ne se lit pas à moitié.
        var errors = Evaluate(new CharacterBuild { SchemaVersion = 2 });

        var error = Assert.Single(errors);
        Assert.Equal(("schemaVersion", CharacterErrorCodes.UnsupportedSchemaVersion), (error.Path, error.Code));
    }

    private static CharacterBuild Complete() => new()
    {
        Species = "human",
        Background = "soldier",
        AbilityScores = new AbilityScoresBuild { Method = AbilityScoreMethod.StandardArray },
        Classes = [new ClassBuild { Class = "fighter", Levels = [Level(1)] }],
    };

    private static ClassLevelBuild Level(int level) => new()
    {
        Level = level,
        HitPoints = new HitPointsBuild { Method = level == 1 ? HitPointsMethod.Max : HitPointsMethod.Average },
    };

    private static IReadOnlyList<CharacterError> Evaluate(CharacterBuild build, CharacterState? state = null) =>
        CharacterEvaluator.Evaluate(build, state, SrdRuleset.Value).Errors;
}
