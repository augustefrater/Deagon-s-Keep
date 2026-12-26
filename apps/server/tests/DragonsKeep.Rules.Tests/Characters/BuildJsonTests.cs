using System.Text.Json;
using DragonsKeep.Rules.Characters;
using DragonsKeep.Rules.Definitions;

namespace DragonsKeep.Rules.Tests.Characters;

/// <summary>Le format du build et de l'état : l'exemple de la section 4.3 du document se lit et se réécrit à l'identique.</summary>
public sealed class BuildJsonTests
{
    /// <summary>La barde elfe acolyte de la section 4.3.</summary>
    public const string ElfBardBuild = """
        {
          "schemaVersion": 1,
          "species": "elf",
          "speciesChoices": {
            "lineage": "high-elf",
            "lineageSpellcastingAbility": "cha",
            "skills": ["perception"]
          },
          "background": "acolyte",
          "backgroundChoices": {
            "abilityBonuses": { "cha": 2, "wis": 1 },
            "originFeat": {
              "feat": "magic-initiate",
              "choices": { "spellcastingAbility": "wis", "cantrips": ["guidance", "sacred-flame"], "spell": "bless" }
            }
          },
          "languages": ["elvish", "dwarvish"],
          "abilityScores": {
            "method": "point-buy",
            "base": { "str": 8, "dex": 14, "con": 13, "int": 12, "wis": 10, "cha": 15 },
            "rolled": null
          },
          "classes": [{
            "class": "bard",
            "preparedSpells": ["healing-word", "charm-person", "thunderwave", "faerie-fire"],
            "spellbook": null,
            "levels": [{
              "level": 1,
              "hitPoints": { "method": "max", "value": 8 },
              "choices": {
                "skills": ["deception", "performance", "persuasion"],
                "tools": ["musical-instrument-lute", "musical-instrument-flute", "musical-instrument-drum"],
                "cantrips": ["vicious-mockery", "dancing-lights"]
              }
            }]
          }]
        }
        """;

    [Fact]
    public void Build_ReadsTheDocumentExample()
    {
        var build = JsonSerializer.Deserialize<CharacterBuild>(ElfBardBuild, RulesJson.Options)!;

        Assert.Equal(("elf", "acolyte"), (build.Species, build.Background));
        Assert.Equal(AbilityScoreMethod.PointBuy, build.AbilityScores!.Method);
        Assert.Equal(15, build.AbilityScores.Base[Ability.Charisma]);
        var level = Assert.Single(Assert.Single(build.Classes).Levels);
        Assert.Equal((HitPointsMethod.Max, 8), (level.HitPoints.Method, level.HitPoints.Value));

        // Les valeurs des choix gardent leur forme JSON : le moteur les lit selon le type que les données déclarent.
        Assert.Equal(JsonValueKind.String, build.SpeciesChoices["lineage"].ValueKind);
        Assert.Equal(JsonValueKind.Array, level.Choices["skills"].ValueKind);
        Assert.Equal("magic-initiate", build.BackgroundChoices["originFeat"].GetProperty("feat").GetString());
    }

    [Fact]
    public void Build_WritesAbilitiesAndMethodsInTheDocumentSpelling()
    {
        var build = new CharacterBuild
        {
            AbilityScores = new AbilityScoresBuild
            {
                Method = AbilityScoreMethod.StandardArray,
                Base = new Dictionary<Ability, int> { [Ability.Strength] = 15, [Ability.Charisma] = 8 },
            },
        };

        var json = JsonSerializer.Serialize(build, RulesJson.Options);

        Assert.Contains("\"method\":\"standard-array\"", json, StringComparison.Ordinal);
        Assert.Contains("\"base\":{\"str\":15,\"cha\":8}", json, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_WithUnknownField_IsRejected()
    {
        // Un champ inconnu est une faute de frappe du client : l'API répondra 400, pas une erreur de build.
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<CharacterBuild>("""{ "specie": "elf" }""", RulesJson.Options));
    }

    [Fact]
    public void State_ReadsTheDocumentExample()
    {
        var state = JsonSerializer.Deserialize<CharacterState>("""
            {
              "schemaVersion": 1,
              "hp": { "current": 9, "temporary": 0 },
              "hitPointDiceUsed": 0,
              "spellSlotsUsed": { "1": 1 },
              "conditions": ["poisoned"],
              "inventory": [{ "id": "0193a5f0-0000-7000-8000-000000000001", "item": "leather-armor", "quantity": 1, "equipped": true }],
              "money": { "cp": 0, "sp": 0, "ep": 0, "gp": 15, "pp": 0 }
            }
            """, RulesJson.Options)!;

        Assert.Equal(9, state.Hp.Current);
        Assert.Equal(1, state.SpellSlotsUsed[1]);
        Assert.True(Assert.Single(state.Inventory).Equipped);
        Assert.Equal(15, state.Money.Gp);
    }
}
