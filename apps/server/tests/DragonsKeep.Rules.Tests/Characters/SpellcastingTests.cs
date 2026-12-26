using DragonsKeep.Rules.Characters;
using DragonsKeep.Rules.Definitions;
using static DragonsKeep.Rules.Tests.Characters.TestBuilds;

namespace DragonsKeep.Rules.Tests.Characters;

/// <summary>
/// L'incantation par source, les emplacements, les sorts préparés et le grimoire. Règles du SRD 5.2.1 :
/// « Spells » (DD = 8 + bonus de maîtrise + modificateur), tables des classes (emplacements, sorts préparés),
/// aptitude Incantation du magicien (grimoire : 6 sorts au niveau 1, puis 2 par niveau).
/// </summary>
public sealed class SpellcastingTests
{
    [Fact]
    public void ElfBard_HasThreeSourcesAndTwoSaveDcs()
    {
        // Cha 17 (+3), Sag 11 (+0), bonus de maîtrise +2.
        var sheet = Sheet(ElfBard());

        Assert.Equal(["bard", "high-elf", "magic-initiate"], sheet.Spellcasting.Select(s => s.Source));
        var bard = sheet.Spellcasting[0];
        Assert.Equal((Ability.Charisma, 13, 5), (bard.Ability, bard.SaveDc, bard.AttackBonus));
        Assert.Equal(["vicious-mockery", "dancing-lights"], bard.Cantrips);
        Assert.Equal(["healing-word", "charm-person", "thunderwave", "faerie-fire"], bard.Spells);

        // Lignée des hauts-elfes : Prestidigitation au niveau 1, avec le Charisme choisi pour la lignée.
        var highElf = sheet.Spellcasting[1];
        Assert.Equal((Ability.Charisma, 13), (highElf.Ability, highElf.SaveDc));
        Assert.Equal(["prestidigitation"], highElf.Cantrips);
        Assert.Empty(highElf.Spells);

        // Initié à la magie (clerc) avec la Sagesse : 8 + 2 + 0.
        var magicInitiate = sheet.Spellcasting[2];
        Assert.Equal((Ability.Wisdom, 10, 2), (magicInitiate.Ability, magicInitiate.SaveDc, magicInitiate.AttackBonus));
        Assert.Equal(["guidance", "sacred-flame"], magicInitiate.Cantrips);
        Assert.Equal(["bless"], magicInitiate.Spells);

        // Barde niveau 1 : 2 emplacements de niveau 1.
        Assert.Equal([new SpellSlotSheet(1, 2, null)], sheet.SpellSlots);
    }

    [Fact]
    public void LineageSpells_ArriveAtCharacterLevelThree()
    {
        var sheet = Sheet(ElfBard().WithLevels(Choices(("expertise", Slugs("performance", "persuasion"))), Choices(("subclass", "college-of-lore"))));

        Assert.Equal(["detect-magic"], sheet.Spellcasting.Single(s => s.Source == "high-elf").Spells);
    }

    [Fact]
    public void DomainSpells_AreAlwaysPreparedWithTheClassAbility()
    {
        // Clerc niveau 3, domaine de la Vie : Aide, Bénédiction, Soins, Restauration partielle (pas encore Soins de groupe).
        var cleric = HumanFighter()
            .WithClass("cleric", Choices(("skills", Slugs("insight", "medicine")), ("divineOrder", "protector"), ("cantrips", Slugs("guidance", "sacred-flame", "thaumaturgy"))))
            .WithLevels(Choices(), Choices(("subclass", "life-domain")));

        var sheet = Sheet(cleric);

        var entry = Assert.Single(sheet.Spellcasting);
        Assert.Equal(("cleric", Ability.Wisdom, 11), (entry.Source, entry.Ability, entry.SaveDc));      // 8 + 2 + Sag 1
        Assert.Equal(["aid", "bless", "cure-wounds", "lesser-restoration"], entry.Spells);
        Assert.Contains(sheet.Features, f => f is { Slug: "life-domain-spells", Applied: true });
        Assert.Equal([new SpellSlotSheet(1, 4, null), new SpellSlotSheet(2, 2, null)], sheet.SpellSlots);
    }

    [Fact]
    public void PactMagic_SlotsAreAllOfTheSameLevel()
    {
        // Occultiste niveau 5 : 2 emplacements, tous de niveau 3.
        var sheet = Sheet(HumanFighter() with { Classes = [Class("warlock", 5)] });

        Assert.Equal([new SpellSlotSheet(3, 2, null)], sheet.SpellSlots);
    }

    [Fact]
    public void UsedSlots_ComeFromTheGameState()
    {
        var state = new CharacterState { Hp = new HitPointsState { Current = 9 }, SpellSlotsUsed = new Dictionary<int, int> { [1] = 1 } };

        Assert.Equal([new SpellSlotSheet(1, 2, 1)], Sheet(ElfBard(), state).SpellSlots);
    }

    [Fact]
    public void NonCaster_HasNoSpellcastingNorSlots()
    {
        var sheet = Sheet(HumanFighter());

        Assert.Empty(sheet.Spellcasting);
        Assert.Empty(sheet.SpellSlots);
    }

    [Theory]
    [InlineData(new[] { "healing-word", "healing-word" }, "classes[0].preparedSpells[1]", "listed twice")]
    [InlineData(new[] { "vicious-mockery" }, "classes[0].preparedSpells[0]", "cantrip")]
    [InlineData(new[] { "invisibility" }, "classes[0].preparedSpells[0]", "no level 2 spell slots")]
    [InlineData(new[] { "magic-missile" }, "classes[0].preparedSpells[0]", "not in the Bard spell list")]
    [InlineData(new[] { "healing-word", "charm-person", "thunderwave", "faerie-fire", "sleep" }, "classes[0].preparedSpells", "at most 4")]
    public void PreparedSpells_FollowTheClassListSlotsAndTable(string[] prepared, string path, string reason)
    {
        var errors = Evaluate(ElfBard().WithSpells(prepared, spellbook: null)).Errors;

        var error = Assert.Single(errors);
        Assert.Equal((path, CharacterErrorCodes.ChoiceInvalid), (error.Path, error.Code));
        Assert.Contains(reason, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Wizard_PreparesFromItsSpellbook()
    {
        var evaluation = Evaluate(Wizard(prepared: ["magic-missile", "shield", "sleep", "mage-armor"]));

        Assert.Empty(evaluation.Errors);
        var entry = Assert.Single(evaluation.Sheet!.Spellcasting);
        Assert.Equal((Ability.Intelligence, 9), (entry.Ability, entry.SaveDc));                         // 8 + 2 + Int −1
    }

    [Fact]
    public void Wizard_CannotPrepareASpellOutsideItsSpellbook()
    {
        var error = Assert.Single(Evaluate(Wizard(prepared: ["magic-missile", "thunderwave"])).Errors);

        Assert.Equal("classes[0].preparedSpells[1]", error.Path);
        Assert.Contains("not in your spellbook", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Wizard_MissingSpellbook_ListsTheLevelOneWizardSpells()
    {
        var error = Assert.Single(Evaluate(Wizard(prepared: [], withSpellbook: false)).Errors);

        Assert.Equal(("classes[0].spellbook", CharacterErrorCodes.ChoiceMissing), (error.Path, error.Code));
        Assert.Contains("magic-missile", error.Options!);
        Assert.DoesNotContain("fireball", error.Options!);
    }

    [Fact]
    public void SpellListsAndSpellbooks_BelongToTheirClasses()
    {
        var fighter = Assert.Single(Evaluate(HumanFighter().WithSpells(["bless"], spellbook: null)).Errors);
        Assert.Equal("classes[0].preparedSpells", fighter.Path);

        var bard = Assert.Single(Evaluate(ElfBard().WithSpells(ElfBard().Classes[0].PreparedSpells, spellbook: ["magic-missile"])).Errors);
        Assert.Equal("classes[0].spellbook", bard.Path);
    }

    private static readonly string[] _spellbook = ["magic-missile", "shield", "sleep", "mage-armor", "detect-magic", "burning-hands"];

    /// <summary>Le guerrier humain refait en magicien : Arcanes et Histoire, trois sorts mineurs, six sorts au grimoire.</summary>
    private static CharacterBuild Wizard(IReadOnlyList<string> prepared, bool withSpellbook = true) =>
        HumanFighter()
            .WithClass("wizard", Choices(("skills", Slugs("arcana", "history")), ("cantrips", Slugs("fire-bolt", "light", "mage-hand"))))
            .WithSpells(prepared, withSpellbook ? _spellbook : null);

    private static CharacterSheet Sheet(CharacterBuild build, CharacterState? state = null) => Evaluate(build, state).Sheet!;
}
