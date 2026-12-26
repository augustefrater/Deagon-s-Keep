using DragonsKeep.Rules.Characters;
using DragonsKeep.Rules.Definitions;
using static DragonsKeep.Rules.Tests.Characters.TestBuilds;

namespace DragonsKeep.Rules.Tests.Characters;

/// <summary>
/// La fiche : compétences, Perception passive, PV, CA, initiative, vitesse, taille, maîtrises et capacités.
/// Le guerrier humain soldat de <see cref="TestBuilds.HumanFighter"/> a For 17 (+3), Dex 13 (+1), Con 15 (+2),
/// Int 8 (−1), Sag 12 (+1), Cha 10 (+0) et un bonus de maîtrise de +2. Règles du SRD 5.2.1 : « Playing the Game »
/// (compétences, initiative), « Equipment » (table « Armor »), aptitudes des classes et dons.
/// </summary>
public sealed class SheetTests
{
    [Fact]
    public void HumanFighter_SkillsAndPassivePerception()
    {
        var sheet = Sheet(HumanFighter());

        // Athlétisme et Intimidation (soldat), Discrétion (Polyvalence), Perception et Survie (guerrier).
        Assert.Equal(["athletics", "intimidation", "perception", "stealth", "survival"], sheet.Skills.Where(s => s.Proficient).Select(s => s.Slug));
        Assert.Equal(new SkillSheet("athletics", 5, true, false), Skill(sheet, "athletics"));    // +3 + 2
        Assert.Equal(new SkillSheet("arcana", -1, false, false), Skill(sheet, "arcana"));        // Int −1
        Assert.Equal(18, sheet.Skills.Count);
        Assert.Equal(13, sheet.PassivePerception);                                               // 10 + 1 + 2
    }

    [Fact]
    public void HumanFighter_InitiativeHitPointsSpeedAndSize()
    {
        var sheet = Sheet(HumanFighter());

        Assert.Equal(3, sheet.Initiative);                                       // Dex +1, Vigilant : + bonus de maîtrise
        Assert.Equal(new HitPointsSheet(12, null, null), sheet.HitPoints);       // d10 au maximum + Con 2
        Assert.Equal(new HitPointDiceSheet(10, 1, null), sheet.HitPointDice);
        Assert.Equal(30, sheet.Speed);
        Assert.Equal(CreatureSize.Medium, sheet.Size);
    }

    [Fact]
    public void HumanFighter_ProficienciesFeatsAndFeatures()
    {
        var sheet = Sheet(HumanFighter());

        Assert.Equal(["heavy", "light", "medium", "shield"], sheet.Proficiencies.Armor);
        Assert.Equal(["martial", "simple"], sheet.Proficiencies.Weapons);
        Assert.Equal(["gaming-set-dice"], sheet.Proficiencies.Tools);
        Assert.Equal(["common", "dwarvish", "elvish"], sheet.Proficiencies.Languages);
        Assert.Equal(["greatsword", "longsword", "shortbow"], sheet.WeaponMasteries);
        // Vigilant par la Polyvalence humaine, Sauvagerie martiale par le soldat, Défense comme style de combat.
        Assert.Equal(
            [new FeatSheet("alert", "Alert", "human"), new FeatSheet("savage-attacker", "Savage Attacker", "soldier"), new FeatSheet("defense", "Defense", "fighter")],
            sheet.Feats);

        // Vigilant : le bonus d'initiative est appliqué, l'échange d'initiative est seulement affiché.
        Assert.Contains(sheet.Features, f => f is { Slug: "initiative-proficiency", Source: "alert", Applied: true });
        Assert.Contains(sheet.Features, f => f is { Slug: "initiative-swap", Applied: false });
        Assert.Contains(sheet.Features, f => f is { Slug: "second-wind", Source: "fighter", Applied: false });
    }

    [Fact]
    public void SizeNotChosen_IsNull()
    {
        Assert.Null(Sheet(HumanFighter() with { SpeciesChoices = HumanFighter().SpeciesChoices.With("size", null) }).Size);
    }

    [Theory]
    [InlineData(null, 11)]                          // 10 + Dex 1
    [InlineData("chain-mail", 17)]                  // 16, armure lourde : pas de Dextérité ; Défense +1 en armure
    [InlineData("scale-mail", 16)]                  // 14 + Dex 1 (plafond 2), Défense +1
    [InlineData("leather-armor", 13)]               // 11 + Dex 1, Défense +1
    public void ArmorClass_FollowsTheArmorTable(string? armor, int armorClass)
    {
        var state = armor is null ? null : State((armor, true));

        Assert.Equal(armorClass, Sheet(HumanFighter(), state).ArmorClass);
    }

    [Fact]
    public void Shield_AddsTwo_AndUnequippedArmorDoesNotCount()
    {
        // Cotte de mailles 16 + bouclier 2 + Défense 1. La cuirasse dans le sac ne compte pas.
        var sheet = Sheet(HumanFighter(), State(("chain-mail", true), ("shield", true), ("breastplate", false)));

        Assert.Equal(19, sheet.ArmorClass);
    }

    [Fact]
    public void TwoArmorsEquipped_AreRefused_AndOnlyTheFirstCounts()
    {
        var evaluation = Evaluate(HumanFighter(), State(("leather-armor", true), ("chain-mail", true)));

        var error = Assert.Single(evaluation.Errors);
        Assert.Equal(("state.inventory[1].equipped", CharacterErrorCodes.InvalidEquipment), (error.Path, error.Code));
        Assert.Equal(13, evaluation.Sheet!.ArmorClass);
    }

    [Fact]
    public void BarbarianUnarmoredDefense_AddsConstitution_AndKeepsTheShield()
    {
        // 10 + Dex 1 + Con 2 = 13 ; le barbare garde ce bénéfice avec un bouclier : 15.
        var barbarian = WithClass(HumanFighter(), "barbarian", Choices(("skills", Slugs("perception", "survival")), ("weaponMasteries", Slugs("greataxe", "handaxe"))));

        Assert.Empty(Evaluate(barbarian).Errors);
        Assert.Equal(13, Sheet(barbarian).ArmorClass);
        Assert.Equal(15, Sheet(barbarian, State(("shield", true))).ArmorClass);
        Assert.Equal(14, Sheet(barbarian).HitPoints.Max);                        // d12 + Con 2
    }

    [Fact]
    public void MonkUnarmoredDefense_AddsWisdom_ButNotWithAShield()
    {
        // 10 + Dex 1 + Sag 1 = 12. Avec un bouclier, le moine perd ce bénéfice : 10 + Dex 1 + bouclier 2 = 13.
        var monk = WithClass(HumanFighter(), "monk", Choices(("skills", Slugs("acrobatics", "history")), ("tools", "cooks-utensils")));

        Assert.Empty(Evaluate(monk).Errors);
        Assert.Equal(12, Sheet(monk).ArmorClass);
        Assert.Equal(13, Sheet(monk, State(("shield", true))).ArmorClass);
    }

    [Fact]
    public void HeavyArmorWithoutTheStrengthRequired_ReducesSpeed()
    {
        // La barde a For 8 : la cotte de mailles (For 13) réduit sa vitesse de 10 pieds. Le guerrier (For 17) non.
        Assert.Equal(20, Sheet(ElfBard(), State(("chain-mail", true))).Speed);
        Assert.Equal(30, Sheet(HumanFighter(), State(("chain-mail", true))).Speed);
    }

    [Fact]
    public void WoodElf_HasSpeedThirtyFive()
    {
        var woodElf = ElfBard() with { SpeciesChoices = ElfBard().SpeciesChoices.With("lineage", "wood-elf") };

        Assert.Equal(35, Sheet(woodElf).Speed);
    }

    [Fact]
    public void Expertise_DoublesTheProficiencyBonus()
    {
        // Barde niveau 2, Expertise en Représentation : Cha +3 + 2 × 2.
        var sheet = Sheet(ElfBard().WithLevels(Choices(("expertise", Slugs("performance", "persuasion")))));

        Assert.Equal(new SkillSheet("performance", 7, true, true), Skill(sheet, "performance"));
        Assert.Equal(new SkillSheet("deception", 5, true, false), Skill(sheet, "deception"));
    }

    [Fact]
    public void HitPoints_AverageAfterLevelOne()
    {
        // Niveau 1 : 10 + 2 ; niveaux 2 et 3 : 6 (moitié du d10 + 1) + 2.
        var sheet = Sheet(HumanFighter().WithLevels([], Choices(("subclass", "champion"))));

        Assert.Equal(28, sheet.HitPoints.Max);
        Assert.Equal(3, sheet.HitPointDice.Total);
    }

    [Fact]
    public void DwarvenToughness_AddsOnePerLevel()
    {
        // Nain : pas de don d'origine ni de taille à choisir. 12 + 1 au niveau 1, puis 8 + 1 par niveau.
        var dwarf = HumanFighter() with { Species = "dwarf", SpeciesChoices = Choices() };

        Assert.Empty(Evaluate(dwarf).Errors);
        Assert.Equal(13, Sheet(dwarf).HitPoints.Max);
        Assert.Equal(31, Sheet(dwarf.WithLevels([], Choices(("subclass", "champion")))).HitPoints.Max);
    }

    [Fact]
    public void RolledHitPoints_UseTheStoredRoll()
    {
        var build = HumanFighter().WithLevels(Choices()).WithHitPoints(2, new HitPointsBuild { Method = HitPointsMethod.Roll, Value = 3 });

        Assert.Empty(Evaluate(build).Errors);
        Assert.Equal(12 + 3 + 2, Sheet(build).HitPoints.Max);
    }

    [Theory]
    [InlineData(1, HitPointsMethod.Average, null, "classes[0].levels[0].hitPoints.method", CharacterErrorCodes.ChoiceInvalid)]
    [InlineData(2, HitPointsMethod.Max, null, "classes[0].levels[1].hitPoints.method", CharacterErrorCodes.ChoiceInvalid)]
    [InlineData(2, HitPointsMethod.Roll, null, "classes[0].levels[1].hitPoints.value", CharacterErrorCodes.ChoiceMissing)]
    [InlineData(2, HitPointsMethod.Roll, 11, "classes[0].levels[1].hitPoints.value", CharacterErrorCodes.ChoiceInvalid)]
    [InlineData(2, HitPointsMethod.Average, 6, "classes[0].levels[1].hitPoints.value", CharacterErrorCodes.ChoiceInvalid)]
    public void HitPointMethods_FollowTheLevel(int level, HitPointsMethod method, int? value, string path, string code)
    {
        var build = HumanFighter().WithLevels(Choices()).WithHitPoints(level, new HitPointsBuild { Method = method, Value = value });

        var error = Assert.Single(Evaluate(build).Errors);
        Assert.Equal((path, code), (error.Path, error.Code));
    }

    [Fact]
    public void GameState_GivesCurrentHitPointsHitDiceUsedAndConditions()
    {
        var state = State() with { Hp = new HitPointsState { Current = 7, Temporary = 3 }, HitPointDiceUsed = 1, Conditions = ["poisoned"] };

        var sheet = Sheet(HumanFighter(), state);

        Assert.Equal(new HitPointsSheet(12, 7, 3), sheet.HitPoints);
        Assert.Equal(1, sheet.HitPointDice.Used);
        Assert.Equal(["poisoned"], sheet.Conditions);
    }

    private static CharacterSheet Sheet(CharacterBuild build, CharacterState? state = null) => Evaluate(build, state).Sheet!;

    private static SkillSheet Skill(CharacterSheet sheet, string slug) => sheet.Skills.Single(s => s.Slug == slug);

    private static CharacterBuild WithClass(CharacterBuild build, string @class, Dictionary<string, System.Text.Json.JsonElement> choices) =>
        build with { Classes = [new ClassBuild { Class = @class, Levels = [Level(1) with { Choices = choices }] }] };

    /// <summary>Un état de jeu dont l'inventaire contient ces objets, portés ou non.</summary>
    private static CharacterState State(params (string Item, bool Equipped)[] items) => new()
    {
        Hp = new HitPointsState { Current = 1 },
        Inventory = [.. items.Select(i => new InventoryLine { Id = Guid.CreateVersion7(), Item = i.Item, Quantity = 1, Equipped = i.Equipped })],
    };
}
