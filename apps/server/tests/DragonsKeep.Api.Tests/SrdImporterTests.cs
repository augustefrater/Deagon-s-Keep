using System.Text.Json.Nodes;
using DragonsKeep.Api.Tests.Infrastructure;
using DragonsKeep.Infrastructure;
using DragonsKeep.Rules.Definitions;
using DragonsKeep.SrdImport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DragonsKeep.Api.Tests;

/// <summary>
/// L'importeur sur le vrai snapshot et sur des copies modifiées. La base est partagée par la collection :
/// le vrai snapshot a pu être importé par un autre test, on ne suppose donc jamais qu'il crée la version.
/// </summary>
[Collection(ApiCollectionDefinition.Name)]
public sealed class SrdImporterTests(ApiFactory factory)
{
    [Fact]
    public async Task Import_ReadsSpellsItemsConditionsAndSkills()
    {
        var result = await ImportAsync(SrdFiles.Repository);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var version = await db.RulesetVersions.SingleAsync(v => v.Id == result.RulesetVersionId);
        Assert.Equal("srd-5.2.1", version.Source);
        Assert.Equal(SrdImportSource.SnapshotName, version.Snapshot);
        Assert.StartsWith("This work includes material from the System Reference Document 5.2.1", version.Attribution, StringComparison.Ordinal);

        // Nombres d'enregistrements du snapshot (Spell.json, Item.json, ConditionDescription.json, SkillDescription.json).
        Assert.Equal(339, await db.Spells.CountAsync(s => s.RulesetVersionId == version.Id));
        Assert.Equal(203, await db.Items.CountAsync(i => i.RulesetVersionId == version.Id));
        Assert.Equal(15, await db.Conditions.CountAsync(c => c.RulesetVersionId == version.Id));
        Assert.Equal(18, await db.Skills.CountAsync(s => s.RulesetVersionId == version.Id));

        var healingWord = await db.Spells.SingleAsync(s => s.RulesetVersionId == version.Id && s.Slug == "healing-word");
        Assert.Equal(1, healingWord.Level);
        Assert.Equal(["bard", "cleric", "druid"], healingWord.ClassSlugs);
        Assert.Equal("Bonus Action", healingWord.Data.CastingTime);

        var shieldSpell = await db.Spells.SingleAsync(s => s.RulesetVersionId == version.Id && s.Slug == "shield");
        Assert.StartsWith("Reaction, which you take when you are hit", shieldSpell.Data.CastingTime, StringComparison.Ordinal);

        var longbow = (await db.Items.SingleAsync(i => i.RulesetVersionId == version.Id && i.Slug == "longbow")).Data.Weapon;
        Assert.NotNull(longbow);
        Assert.True(longbow.Martial);
        Assert.Equal("1d8", longbow.Damage);
        Assert.Equal(["ammunition", "heavy", "two-handed"], longbow.Properties.Order(StringComparer.Ordinal));
        Assert.Equal("slow", longbow.Mastery);
        Assert.Equal((150, 600), (longbow.NormalRange, longbow.LongRange));

        var longsword = (await db.Items.SingleAsync(i => i.RulesetVersionId == version.Id && i.Slug == "longsword")).Data.Weapon;
        Assert.Equal("1d10", longsword?.VersatileDamage);

        // Une armure de chaque catégorie, catégorie déduite de la règle de Dextérité.
        var armors = await db.Items
            .Where(i => i.RulesetVersionId == version.Id && i.Category == "armor")
            .ToDictionaryAsync(i => i.Slug, i => i.Data.Armor);
        Assert.Equal(13, armors.Count);
        Assert.Equal(new ArmorProperties { Category = ArmorCategory.Heavy, ArmorClass = 18, AddDexterity = false, StrengthRequired = 15, StealthDisadvantage = true }, armors["plate-armor"]);
        Assert.Equal(ArmorCategory.Medium, armors["breastplate"]?.Category);
        Assert.Equal(2, armors["breastplate"]?.DexterityCap);
        Assert.Equal(ArmorCategory.Light, armors["studded-leather-armor"]?.Category);
        Assert.Equal(new ArmorProperties { Category = ArmorCategory.Shield, ArmorClass = 2, AddDexterity = false, StealthDisadvantage = false }, armors["shield"]);

        var sleightOfHand = await db.Skills.SingleAsync(s => s.RulesetVersionId == version.Id && s.Slug == "sleight-of-hand");
        Assert.Equal("Sleight of Hand", sleightOfHand.Name);
        Assert.Equal(Ability.Dexterity, sleightOfHand.Data.Ability);

        var poisoned = await db.Conditions.SingleAsync(c => c.RulesetVersionId == version.Id && c.Slug == "poisoned");
        Assert.Equal("Poisoned", poisoned.Name);
    }

    [Fact]
    public async Task Import_ReadsSpeciesBackgroundsAndLanguages()
    {
        var result = await ImportAsync(SrdFiles.Repository);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var version = result.RulesetVersionId;
        Assert.Equal(9, await db.Species.CountAsync(s => s.RulesetVersionId == version));
        Assert.Equal(4, await db.Backgrounds.CountAsync(b => b.RulesetVersionId == version));
        // 10 langues standard (Commun compris) et 9 rares, tables du SRD 5.2.1.
        var languages = await db.Languages.Where(l => l.RulesetVersionId == version).ToListAsync();
        Assert.Equal((10, 9), (languages.Count(l => l.Data.Standard), languages.Count(l => !l.Data.Standard)));

        var species = await db.Species.Where(s => s.RulesetVersionId == version).ToDictionaryAsync(s => s.Slug, s => s.Data);

        // Taille et vitesse lues dans la source ; la taille au choix devient le choix « size ».
        Assert.Equal([CreatureSize.Medium], species["goliath"].Sizes);
        Assert.Equal(35, species["goliath"].Speed);
        Assert.Equal([CreatureSize.Medium, CreatureSize.Small], species["human"].Sizes);
        Assert.Equal(["medium", "small"], species["human"].Choices.Single(c => c.Key == "size").Options);
        Assert.DoesNotContain(species["dwarf"].Choices, c => c.Key == "size");

        // Texte des traits depuis la source, effets depuis le complément ; taille et vitesse ne sont pas des traits.
        var toughness = species["dwarf"].Traits.Single(t => t.Slug == "dwarven-toughness");
        Assert.StartsWith("Your Hit Point maximum increases by 1", toughness.Description, StringComparison.Ordinal);
        Assert.Equal([new ModifierEffect { Target = ModifierTarget.HitPointsPerLevel, Value = 1 }], toughness.Effects);
        Assert.DoesNotContain(species["dwarf"].Traits, t => t.Slug is "size" or "speed");

        var highElf = species["elf"].Lineages.Single(l => l.Slug == "high-elf");
        Assert.Equal(["prestidigitation", "detect-magic", "misty-step"], highElf.Traits.Single().Spells.Select(s => s.Spell));
        Assert.Equal(["int", "wis", "cha"], species["elf"].Choices.Single(c => c.Key == "lineageSpellcastingAbility").Options);
        Assert.Equal(10, species["dragonborn"].Lineages.Count);
        Assert.Equal("thaumaturgy", species["tiefling"].Traits.Single(t => t.Slug == "otherworldly-presence").Spells.Single().Spell);

        var acolyte = (await db.Backgrounds.SingleAsync(b => b.RulesetVersionId == version && b.Slug == "acolyte")).Data;
        Assert.Contains("- **Skill Proficiencies:** Insight and Religion", acolyte.Description, StringComparison.Ordinal);
        Assert.Equal(["insight", "religion", "calligraphers-supplies"], acolyte.Proficiencies.Select(p => p.Slug));
        Assert.Equal("magic-initiate", acolyte.OriginFeat.Feat);
        Assert.Equal(["cleric"], acolyte.OriginFeat.FixedChoices["spellList"]);
        var bonuses = acolyte.Choices.Single(c => c.Key == "abilityBonuses");
        Assert.Equal((ChoiceKind.AbilityScoreIncrease, 3), (bonuses.Kind, bonuses.Count));
        Assert.Equal(["int", "wis", "cha"], bonuses.Options);
    }

    [Fact]
    public async Task Import_ReadsClassesWithTheirTablesAndSubclasses()
    {
        var result = await ImportAsync(SrdFiles.Repository);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var classes = await db.Classes
            .Where(c => c.RulesetVersionId == result.RulesetVersionId)
            .ToDictionaryAsync(c => c.Slug, c => c.Data);
        Assert.Equal(12, classes.Count);
        Assert.All(classes.Values, c => Assert.Equal(Enumerable.Range(1, 20), c.Levels.Select(l => l.Level)));
        Assert.All(classes.Values, c => Assert.Single(c.Subclasses));

        // Barde, tables du SRD 5.2.1 : dé de vie, jets de sauvegarde, sorts mineurs, préparés et emplacements.
        var bard = classes["bard"];
        Assert.Equal(8, bard.HitDie);
        Assert.Equal([Ability.Charisma, Ability.Dexterity], bard.SavingThrows);
        Assert.Equal((2, 4), (bard.Levels[0].Cantrips, bard.Levels[0].PreparedSpells));
        Assert.Equal([2], bard.Levels[0].SpellSlots);
        Assert.Equal([4, 3, 3, 3, 3, 2, 2, 1, 1], bard.Levels[19].SpellSlots);
        Assert.Equal("D6", bard.Levels[0].Columns["Bardic Die"]);
        Assert.Equal(new SpellcastingDefinition
        {
            Ability = Ability.Charisma,
            ChangeOn = SpellPreparationChange.LevelUp,
            ChangeScope = SpellPreparationScope.OneSpell,
            SlotRecovery = RestKind.LongRest,
        }, bard.Spellcasting);
        // Niveaux corrigés par le complément : la sous-classe au 3, l'Expertise aussi au 9 ; la liste de sorts ignorée.
        Assert.Contains(bard.Levels[2].Features, f => f.Slug == "bard-subclass");
        Assert.Contains(bard.Levels[8].Features, f => f.Slug == "expertise");
        Assert.DoesNotContain(bard.Levels.SelectMany(l => l.Features), f => f.Slug == "bard-spell-list");
        Assert.Equal(["skills", "tools"], bard.Levels[0].Choices.Select(c => c.Key));
        Assert.Equal(ChoiceKind.Subclass, bard.Levels[2].Choices.Single().Kind);

        // Magie de pacte : 2 emplacements de niveau 3 au niveau 5 d'occultiste, rendus par un repos court.
        Assert.Equal([0, 0, 2], classes["warlock"].Levels[4].SpellSlots);
        Assert.Equal(RestKind.ShortRest, classes["warlock"].Spellcasting?.SlotRecovery);

        Assert.Null(classes["fighter"].Spellcasting);
        Assert.Equal(3, classes["fighter"].Levels[0].WeaponMasteries);
        Assert.Equal(2, classes["rogue"].Levels[19].WeaponMasteries);
        Assert.Equal([4, 6, 8, 12, 14, 16, 19], classes["fighter"].Levels.Where(l => l.Choices.Any(c => c.Key == "feat")).Select(l => l.Level));

        var unarmoredDefense = Assert.IsType<UnarmoredArmorClassEffect>(
            classes["monk"].Levels[0].Features.Single(f => f.Slug == "unarmored-defense").Effects.Single());
        Assert.Equal([Ability.Dexterity, Ability.Wisdom], unarmoredDefense.Abilities);
        Assert.False(unarmoredDefense.ShieldAllowed);

        // Ordre divin : un choix d'options, chacune avec ses effets.
        var divineOrder = classes["cleric"].Levels[0].Choices.Single(c => c.Key == "divineOrder");
        Assert.Equal(ChoiceKind.Option, divineOrder.Kind);
        Assert.Equal(["protector", "thaumaturge"], divineOrder.Features.Select(f => f.Slug));
        Assert.Contains(new ProficiencyEffect { Kind = ProficiencyKind.Armor, Slug = "heavy" }, divineOrder.Features[0].Effects);

        // Sorts de domaine depuis le tableau de la source.
        var lifeDomain = classes["cleric"].Subclasses.Single();
        var domainSpells = lifeDomain.Levels.Single(l => l.Level == 3).Features.Single(f => f.Slug == "life-domain-spells").Spells;
        Assert.Equal(["aid", "bless", "cure-wounds", "lesser-restoration"], domainSpells.Where(s => s.Level == 3).Select(s => s.Spell));
        Assert.Equal(9, domainSpells.Max(s => s.Level));
    }

    [Fact]
    public async Task Import_ReadsFeatsWithPrerequisitesChoicesAndEffects()
    {
        var result = await ImportAsync(SrdFiles.Repository);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var entries = await db.Feats.Where(f => f.RulesetVersionId == result.RulesetVersionId).ToListAsync();
        var feats = entries.ToDictionary(f => f.Slug, f => f.Data);

        // 17 dons du SRD 5.2.1 : 4 d'origine, 2 généraux, 4 styles de combat, 7 faveurs épiques.
        Assert.Equal(17, feats.Count);
        Assert.Equal([4, 2, 4, 7], Enum.GetValues<FeatCategory>().Select(c => entries.Count(f => f.Category == c)));
        Assert.All(entries, f => Assert.Equal(f.Category, f.Data.Category));

        var alert = Assert.IsType<ModifierEffect>(feats["alert"].Benefits.Single(b => b.Slug == "initiative-proficiency").Effects.Single());
        Assert.Equal((ModifierTarget.Initiative, true), (alert.Target, alert.AddProficiencyBonus));
        Assert.Equal(["initiative-proficiency", "initiative-swap"], feats["alert"].Benefits.Select(b => b.Slug));

        // Les clés des choix d'Initié à la magie sont celles du build (section 4.3 du document).
        var magicInitiate = feats["magic-initiate"];
        Assert.True(magicInitiate.Repeatable);
        Assert.Null(magicInitiate.Prerequisite);
        Assert.Equal(["spellList", "spellcastingAbility", "cantrips", "spell"], magicInitiate.Choices.Select(c => c.Key));
        Assert.Equal(1, magicInitiate.Choices.Single(c => c.Key == "spell").MaxSpellLevel);
        Assert.False(feats["alert"].Repeatable);

        // Un bénéfice sans nom prend le slug et le nom du don.
        var savageAttacker = feats["savage-attacker"].Benefits.Single();
        Assert.Equal(("savage-attacker", "Savage Attacker"), (savageAttacker.Slug, savageAttacker.Name));

        var grappler = feats["grappler"].Prerequisite!;
        Assert.Equal(4, grappler.MinimumLevel);
        Assert.Equal([Ability.Strength, Ability.Dexterity], grappler.Abilities);
        Assert.Equal(13, grappler.AbilityMinimum);
        Assert.True(feats["archery"].Prerequisite!.RequiresFightingStyle);
        Assert.Equal((19, true), (feats["boon-of-spell-recall"].Prerequisite!.MinimumLevel, feats["boon-of-spell-recall"].Prerequisite!.RequiresSpellcasting));
        Assert.Equal(30, feats["boon-of-fate"].Choices.Single().ScoreMaximum);
        Assert.Equal(ChoiceKind.SkillOrTool, feats["skilled"].Choices.Single().Kind);
    }

    [Fact]
    public async Task Import_SameContentTwice_KeepsOneVersion()
    {
        var first = await ImportAsync(SrdFiles.Repository);
        var second = await ImportAsync(SrdFiles.Repository);

        Assert.False(second.Created);
        Assert.Equal(first.RulesetVersionId, second.RulesetVersionId);
    }

    [Fact]
    public async Task Import_ChangedComplement_CreatesNewVersionAndKeepsTheOld()
    {
        var original = await ImportAsync(SrdFiles.Repository);
        using var copy = new SrdCopy();
        var skills = JsonNode.Parse(await File.ReadAllTextAsync(copy.EffectsFile("skills.json")))!;
        skills["stealth"]!["name"] = "Stealth (changed)";
        await File.WriteAllTextAsync(copy.EffectsFile("skills.json"), skills.ToJsonString());

        var changed = await ImportAsync(copy.Source);

        Assert.True(changed.Created);
        Assert.NotEqual(original.RulesetVersionId, changed.RulesetVersionId);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal("Stealth (changed)", await SkillNameAsync(db, changed.RulesetVersionId, "stealth"));
        Assert.Equal("Stealth", await SkillNameAsync(db, original.RulesetVersionId, "stealth"));
    }

    [Fact]
    public async Task Import_FailingInTheDatabase_LeavesNoRow()
    {
        using var copy = new SrdCopy();
        // Un sort de niveau 10 passe la lecture mais pas la contrainte ck_spells_level : l'erreur arrive
        // pendant l'écriture, après l'insertion de la version et d'autres lignes dans la même transaction.
        var spells = JsonNode.Parse(await File.ReadAllTextAsync(copy.SnapshotFile("Spell.json")))!.AsArray();
        spells[^1]!["fields"]!["level"] = 10;
        await File.WriteAllTextAsync(copy.SnapshotFile("Spell.json"), spells.ToJsonString());

        await Assert.ThrowsAsync<DbUpdateException>(() => ImportAsync(copy.Source));

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.False(await db.RulesetVersions.AnyAsync(v => v.Snapshot == copy.SnapshotName));
    }

    [Theory]
    [InlineData("missing", "aucun complément pour stealth")]
    [InlineData("unknown", "slugs absents de la source : stealthh")]
    public async Task Import_WithMissingOrUnknownComplement_Fails(string change, string expectedMessage)
    {
        using var copy = new SrdCopy();
        var skills = JsonNode.Parse(await File.ReadAllTextAsync(copy.EffectsFile("skills.json")))!.AsObject();
        if (change == "missing")
        {
            skills.Remove("stealth");
        }
        else
        {
            skills["stealthh"] = new JsonObject { ["name"] = "Stealth", ["ability"] = "dex" };
        }

        await File.WriteAllTextAsync(copy.EffectsFile("skills.json"), skills.ToJsonString());

        var exception = await Assert.ThrowsAsync<InvalidDataException>(() => ImportAsync(copy.Source));
        Assert.Contains(expectedMessage, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Import_WithMissingSpeciesComplement_Fails()
    {
        using var copy = new SrdCopy();
        await EditEffectsAsync(copy, "species.json", species => species.AsObject().Remove("tiefling"));

        var exception = await Assert.ThrowsAsync<InvalidDataException>(() => ImportAsync(copy.Source));
        Assert.Contains("species.json : aucun complément pour tiefling", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Import_WithEffectOnUnknownTrait_Fails()
    {
        using var copy = new SrdCopy();
        await EditEffectsAsync(copy, "species.json", species =>
            species["dwarf"]!["traits"]!["dwarven-toughnes"] = species["dwarf"]!["traits"]!["dwarven-toughness"]!.DeepClone());

        var exception = await Assert.ThrowsAsync<InvalidDataException>(() => ImportAsync(copy.Source));
        Assert.Contains("dwarven-toughnes", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("backgrounds.json", "acolyte", "religon")]
    [InlineData("species.json", "tiefling", "thaumaturgie")]
    public async Task Import_WithUnknownReference_Fails(string file, string slug, string typo)
    {
        using var copy = new SrdCopy();
        await EditEffectsAsync(copy, file, complements =>
        {
            if (file == "backgrounds.json")
            {
                complements[slug]!["proficiencies"]![1]!["slug"] = typo;
            }
            else
            {
                complements[slug]!["traits"]!["otherworldly-presence"]!["spells"]![0]!["spell"] = typo;
            }
        });

        var exception = await Assert.ThrowsAsync<InvalidDataException>(() => ImportAsync(copy.Source));
        Assert.Contains($"« {typo} »", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("featureLevels", "l'aptitude deflect-attacks n'a pas de niveau")]
    [InlineData("subclasses", "aucun complément pour warrior-of-the-open-hand")]
    [InlineData("spellcasting", "incantation « NONE » dans la source")]
    public async Task Import_WithInconsistentClassComplement_Fails(string change, string expectedMessage)
    {
        using var copy = new SrdCopy();
        await EditEffectsAsync(copy, "classes.json", classes =>
        {
            var monk = classes["monk"]!.AsObject();
            switch (change)
            {
                case "featureLevels":
                    monk.Remove("featureLevels");
                    break;
                case "subclasses":
                    monk["subclasses"]!.AsObject().Remove("warrior-of-the-open-hand");
                    break;
                default:
                    monk["spellcasting"] = classes["wizard"]!["spellcasting"]!.DeepClone();
                    break;
            }
        });

        var exception = await Assert.ThrowsAsync<InvalidDataException>(() => ImportAsync(copy.Source));
        Assert.Contains(expectedMessage, exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("originFeat", "« grappler » n'est pas un don d'origine")]
    [InlineData("fixedChoiceKey", "le don « magic-initiate » n'a pas de choix « spellLists »")]
    [InlineData("fixedChoiceCount", "demande 1 option(s), 2 fixée(s)")]
    [InlineData("fixedChoiceOption", "« fighter »")]
    [InlineData("featOption", "« alertt »")]
    [InlineData("benefit", "bénéfices absents de la source : initiative-proficiencyy")]
    public async Task Import_WithInvalidFeatReference_Fails(string change, string expectedMessage)
    {
        using var copy = new SrdCopy();
        var (file, edit) = change switch
        {
            "originFeat" => ("backgrounds.json", (Action<JsonNode>)(b => b["criminal"]!["originFeat"]!["feat"] = "grappler")),
            "fixedChoiceKey" => ("backgrounds.json", b => b["acolyte"]!["originFeat"]!["fixedChoices"] = new JsonObject { ["spellLists"] = new JsonArray("cleric") }),
            "fixedChoiceCount" => ("backgrounds.json", b => b["acolyte"]!["originFeat"]!["fixedChoices"]!["spellList"] = new JsonArray("cleric", "druid")),
            "fixedChoiceOption" => ("backgrounds.json", b => b["acolyte"]!["originFeat"]!["fixedChoices"]!["spellList"] = new JsonArray("fighter")),
            "featOption" => ("species.json", s => s["human"]!["choices"]!.AsArray().Single(c => (string?)c!["key"] == "originFeat")!["options"]![0] = "alertt"),
            _ => ("feats.json", f => f["alert"]!["benefits"]!["initiative-proficiencyy"] = f["alert"]!["benefits"]!["initiative-proficiency"]!.DeepClone()),
        };
        await EditEffectsAsync(copy, file, edit);

        var exception = await Assert.ThrowsAsync<InvalidDataException>(() => ImportAsync(copy.Source));
        Assert.Contains(expectedMessage, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Import_WithUnreadableFeatPrerequisite_Fails()
    {
        using var copy = new SrdCopy();
        var feats = JsonNode.Parse(await File.ReadAllTextAsync(copy.SnapshotFile("Feat.json")))!.AsArray();
        feats.Single(f => (string?)f!["pk"] == "srd-2024_grappler")!["fields"]!["prerequisite"] = "Level 4+, Elf Species";
        await File.WriteAllTextAsync(copy.SnapshotFile("Feat.json"), feats.ToJsonString());

        var exception = await Assert.ThrowsAsync<InvalidDataException>(() => ImportAsync(copy.Source));
        Assert.Contains("prérequis illisible « Elf Species »", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Import_WithContentFromAnotherDocument_Fails()
    {
        using var copy = new SrdCopy();
        var conditions = JsonNode.Parse(await File.ReadAllTextAsync(copy.SnapshotFile("ConditionDescription.json")))!.AsArray();
        conditions[0]!["fields"]!["document"] = "third-party";
        await File.WriteAllTextAsync(copy.SnapshotFile("ConditionDescription.json"), conditions.ToJsonString());

        var exception = await Assert.ThrowsAsync<InvalidDataException>(() => ImportAsync(copy.Source));
        Assert.Contains("third-party", exception.Message, StringComparison.Ordinal);
    }

    private static async Task EditEffectsAsync(SrdCopy copy, string file, Action<JsonNode> edit)
    {
        var json = JsonNode.Parse(await File.ReadAllTextAsync(copy.EffectsFile(file)))!;
        edit(json);
        await File.WriteAllTextAsync(copy.EffectsFile(file), json.ToJsonString());
    }

    private async Task<SrdImportResult> ImportAsync(SrdImportSource source)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var importer = new SrdImporter(scope.ServiceProvider.GetRequiredService<AppDbContext>(), TimeProvider.System);
        return await importer.ImportAsync(source);
    }

    private static Task<string> SkillNameAsync(AppDbContext db, Guid version, string slug) =>
        db.Skills.Where(s => s.RulesetVersionId == version && s.Slug == slug).Select(s => s.Name).SingleAsync();
}
