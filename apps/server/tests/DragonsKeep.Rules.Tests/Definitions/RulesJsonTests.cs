using System.Text.Json;
using DragonsKeep.Rules.Definitions;

namespace DragonsKeep.Rules.Tests.Definitions;

/// <summary>
/// Le format des définitions tel que l'écrivent l'importeur et les compléments de data/effects/,
/// et tel que le relit la base : ces tests fixent le contrat JSON.
/// </summary>
public sealed class RulesJsonTests
{
    [Fact]
    public void Effects_AreWrittenWithTheirTypeDiscriminator()
    {
        var feature = new FeatureDefinition
        {
            Slug = "unarmored-defense",
            Name = "Unarmored Defense",
            Description = "…",
            Effects =
            [
                new UnarmoredArmorClassEffect { Base = 10, Abilities = [Ability.Dexterity, Ability.Constitution], ShieldAllowed = true },
                new ModifierEffect { Target = ModifierTarget.Initiative, AddProficiencyBonus = true },
                new ProficiencyEffect { Kind = ProficiencyKind.Armor, Slug = "shield" },
            ],
        };

        var json = JsonSerializer.Serialize(feature, RulesJson.Options);

        Assert.Contains("""{"type":"unarmoredArmorClass","base":10,"abilities":["dex","con"],"shieldAllowed":true}""", json, StringComparison.Ordinal);
        Assert.Contains("""{"type":"modifier","target":"initiative","value":0,"addProficiencyBonus":true""", json, StringComparison.Ordinal);
        Assert.Contains("""{"type":"proficiency","kind":"armor","slug":"shield"}""", json, StringComparison.Ordinal);
    }

    [Fact]
    public void Effects_RoundTripToTheSameJson()
    {
        var effects = new List<EffectDefinition>
        {
            new ModifierEffect { Target = ModifierTarget.ArmorClass, Value = 1, When = ModifierCondition.Armored },
            new ModifierEffect { Target = ModifierTarget.Strength, Value = 4, Maximum = 25 },
            new ProficiencyEffect { Kind = ProficiencyKind.Skill, Slug = "perception" },
        };

        var json = JsonSerializer.Serialize(effects, RulesJson.Options);
        var read = JsonSerializer.Deserialize<List<EffectDefinition>>(json, RulesJson.Options);

        Assert.Equal(json, JsonSerializer.Serialize(read, RulesJson.Options));
        var defense = Assert.IsType<ModifierEffect>(read![0]);
        Assert.Equal(ModifierCondition.Armored, defense.When);
    }

    [Fact]
    public void Effect_WithTypeNotFirst_IsStillRead()
    {
        // Relu depuis une colonne jsonb, l'ordre des clés n'est pas conservé : « type » peut arriver en dernier.
        const string json = """{"slug":"perception","kind":"skill","type":"proficiency"}""";

        var effect = JsonSerializer.Deserialize<EffectDefinition>(json, RulesJson.Options);

        var proficiency = Assert.IsType<ProficiencyEffect>(effect);
        Assert.Equal("perception", proficiency.Slug);
    }

    [Fact]
    public void Effect_OfUnknownType_IsRejected()
    {
        // Un type d'effet que le moteur ne connaît pas ne doit jamais être stocké silencieusement.
        const string json = """{"type":"teleport","distance":30}""";

        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<EffectDefinition>(json, RulesJson.Options));
    }

    [Fact]
    public void Definition_WithUnknownProperty_IsRejected()
    {
        // Faute de frappe typique d'un complément écrit à la main : « sped » au lieu de « speed ».
        const string json = """{"slug":"dwarf","name":"Dwarf","sizes":["medium"],"sped":30}""";

        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<SpeciesDefinition>(json, RulesJson.Options));
    }

    [Fact]
    public void Complements_WithDuplicateSlug_AreRejected()
    {
        // Deux compléments pour le même slug : sans AllowDuplicateProperties = false, le second écraserait le premier.
        const string json = """{"stealth":{"name":"Stealth"},"stealth":{"name":"Stealth (bis)"}}""";

        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json, RulesJson.Options));
    }

    [Theory]
    [InlineData("""{"slug":"dwarf","name":"Dwarf","sizes":["medium"]}""")]
    [InlineData("""{"slug":"dwarf","name":null,"sizes":["medium"],"speed":30}""")]
    public void Definition_WithMissingOrNullRequiredProperty_IsRejected(string json)
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<SpeciesDefinition>(json, RulesJson.Options));
    }

    [Fact]
    public void Definitions_CarryTheirSchemaVersion()
    {
        var condition = new ConditionDefinition { Slug = "poisoned", Name = "Poisoned", Description = "…" };

        var json = JsonSerializer.SerializeToElement(condition, RulesJson.Options);

        // L'ordre des clés n'a pas de sens (jsonb ne le garde pas) : on vérifie la valeur, pas la position.
        Assert.Equal(RulesDefinition.CurrentSchemaVersion, json.GetProperty("schemaVersion").GetInt32());
    }

    [Fact]
    public void Enums_UseTheApiSpelling()
    {
        var feat = new FeatDefinition
        {
            Slug = "defense",
            Name = "Defense",
            Category = FeatCategory.FightingStyle,
            Prerequisite = new FeatPrerequisite { Abilities = [Ability.Strength, Ability.Dexterity], AbilityMinimum = 13 },
        };

        var json = JsonSerializer.Serialize(feat, RulesJson.Options);

        Assert.Contains("\"category\":\"fightingStyle\"", json, StringComparison.Ordinal);
        Assert.Contains("\"abilities\":[\"str\",\"dex\"]", json, StringComparison.Ordinal);
    }

    [Fact]
    public void ClassDefinition_ReadsTheFormatWrittenByTheImporter()
    {
        // Extrait du barde, au format complet : c'est ce que contient la colonne data de rules.classes.
        const string json = """
            {
              "schemaVersion": 1,
              "slug": "bard",
              "name": "Bard",
              "hitDie": 8,
              "savingThrows": ["dex", "cha"],
              "proficiencies": [{ "kind": "armor", "slug": "light" }, { "kind": "weapon", "slug": "simple" }],
              "spellcasting": { "ability": "cha", "changeOn": "levelUp", "changeScope": "oneSpell", "slotRecovery": "longRest" },
              "levels": [{
                "level": 1,
                "cantrips": 2,
                "preparedSpells": 4,
                "spellSlots": [2],
                "features": [{ "slug": "bardic-inspiration", "name": "Bardic Inspiration", "description": "…" }],
                "choices": [
                  { "key": "skills", "kind": "skill", "count": 3 },
                  { "key": "tools", "kind": "tool", "count": 3, "options": ["lute", "flute", "drum"] },
                  { "key": "cantrips", "kind": "cantrip", "count": 2, "maxSpellLevel": 0 }
                ]
              }]
            }
            """;

        var bard = JsonSerializer.Deserialize<ClassDefinition>(json, RulesJson.Options);

        Assert.NotNull(bard);
        Assert.Equal(8, bard.HitDie);
        Assert.Equal(SpellPreparationChange.LevelUp, bard.Spellcasting?.ChangeOn);
        var level1 = Assert.Single(bard.Levels);
        Assert.Equal([2], level1.SpellSlots);
        var skills = level1.Choices[0];
        Assert.Equal((ChoiceKind.Skill, 3), (skills.Kind, skills.Count));
        Assert.Empty(skills.Options); // vide : n'importe quelle compétence
        Assert.Empty(bard.Subclasses);
    }

    [Fact]
    public void BackgroundDefinition_FixesSomeChoicesOfItsOriginFeat()
    {
        const string json = """
            {
              "slug": "acolyte",
              "name": "Acolyte",
              "description": "…",
              "proficiencies": [{ "kind": "skill", "slug": "insight" }, { "kind": "skill", "slug": "religion" }],
              "originFeat": { "feat": "magic-initiate", "fixedChoices": { "spellList": ["cleric"] } },
              "choices": [{ "key": "abilityBonuses", "kind": "abilityScoreIncrease", "count": 3, "options": ["int", "wis", "cha"] }]
            }
            """;

        var acolyte = JsonSerializer.Deserialize<BackgroundDefinition>(json, RulesJson.Options);

        Assert.Equal(["cleric"], acolyte!.OriginFeat.FixedChoices["spellList"]);
        Assert.Equal(ChoiceKind.AbilityScoreIncrease, Assert.Single(acolyte.Choices).Kind);
    }
}
