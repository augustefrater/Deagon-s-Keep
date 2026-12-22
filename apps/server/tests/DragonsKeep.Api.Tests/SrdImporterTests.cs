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
        Assert.Equal(SrdFiles.SnapshotName, version.Snapshot);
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
    public async Task Import_WithContentFromAnotherDocument_Fails()
    {
        using var copy = new SrdCopy();
        var conditions = JsonNode.Parse(await File.ReadAllTextAsync(copy.SnapshotFile("ConditionDescription.json")))!.AsArray();
        conditions[0]!["fields"]!["document"] = "third-party";
        await File.WriteAllTextAsync(copy.SnapshotFile("ConditionDescription.json"), conditions.ToJsonString());

        var exception = await Assert.ThrowsAsync<InvalidDataException>(() => ImportAsync(copy.Source));
        Assert.Contains("third-party", exception.Message, StringComparison.Ordinal);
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
