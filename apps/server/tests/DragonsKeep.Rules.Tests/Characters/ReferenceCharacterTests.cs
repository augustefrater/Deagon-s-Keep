using System.Text.Json;
using DragonsKeep.Rules.Characters;
using DragonsKeep.Rules.Definitions;

namespace DragonsKeep.Rules.Tests.Characters;

/// <summary>
/// Les quatre personnages de référence, fiche complète. Chaque valeur est calculée à la main depuis le SRD 5.2.1 :
/// modificateur = (valeur − 10) / 2 arrondi vers le bas, bonus de maîtrise +2 aux niveaux 1 à 4,
/// DD des sorts = 8 + bonus de maîtrise + modificateur.
/// </summary>
public sealed class ReferenceCharacterTests
{
    [Fact]
    public void DwarfFighter_HeavyArmorShieldDefenseAndDwarvenToughness()
    {
        // For 17 (+3), Dex 12 (+1), Con 15 (+2), Int 8 (−1), Sag 13 (+1), Cha 10 (+0).
        var sheet = Sheet(ReferenceCharacters.DwarfFighter, ReferenceCharacters.DwarfFighterState);

        Assert.Equal(3, sheet.Level);
        AssertAbilities(sheet, (17, 3, 5), (12, 1, 1), (15, 2, 4), (8, -1, -1), (13, 1, 1), (10, 0, 0));   // sauvegardes For et Con

        // PV : niveau 1 : 10 + 2 + 1 (Robustesse naine) = 13 ; niveaux 2 et 3 : 6 + 2 + 1 = 9 chacun. 31 en tout.
        Assert.Equal(new HitPointsSheet(31, 31, 0), sheet.HitPoints);
        Assert.Equal(new HitPointDiceSheet(10, 3, 0), sheet.HitPointDice);

        // CA : cotte de mailles 16 (lourde, sans Dextérité) + bouclier 2 + Défense 1 (en armure).
        // Vitesse : For 17 ≥ 13, la cotte de mailles ne ralentit pas.
        Assert.Equal((19, 1, 30, CreatureSize.Medium), (sheet.ArmorClass, sheet.Initiative, sheet.Speed, sheet.Size));

        AssertSkills(sheet, ("athletics", 5), ("intimidation", 2), ("perception", 3), ("survival", 3));
        Assert.Equal(13, sheet.PassivePerception);
        Assert.Equal(["handaxe", "longsword", "shortbow"], sheet.WeaponMasteries);
        Assert.Equal(["common", "dwarvish", "giant"], sheet.Proficiencies.Languages);
        Assert.Equal(["savage-attacker", "defense"], sheet.Feats.Select(f => f.Slug));
        Assert.Contains(sheet.Features, f => f is { Slug: "dwarven-toughness", Source: "dwarf", Applied: true });
        Assert.Contains(sheet.Features, f => f is { Slug: "improved-critical", Source: "champion" });
        Assert.Empty(sheet.Spellcasting);
    }

    [Fact]
    public void ElfBard_BackgroundBonusesLineageAndMagicInitiate()
    {
        // For 8 (−1), Dex 14 (+2), Con 13 (+1), Int 12 (+1), Sag 10 + 1 = 11 (+0), Cha 15 + 2 = 17 (+3).
        var sheet = Sheet(BuildJsonTests.ElfBardBuild);

        AssertAbilities(sheet, (8, -1, -1), (14, 2, 4), (13, 1, 1), (12, 1, 1), (11, 0, 0), (17, 3, 5));   // sauvegardes Dex et Cha
        Assert.Equal(new HitPointsSheet(9, null, null), sheet.HitPoints);                                    // d8 + Con 1
        Assert.Equal((12, 2, 30, CreatureSize.Medium), (sheet.ArmorClass, sheet.Initiative, sheet.Speed, sheet.Size));

        // Barde : Tromperie, Représentation, Persuasion ; acolyte : Perspicacité, Religion ; Sens aiguisés : Perception.
        AssertSkills(sheet, ("deception", 5), ("insight", 2), ("perception", 2), ("performance", 5), ("persuasion", 5), ("religion", 3));
        Assert.Equal(12, sheet.PassivePerception);

        // Deux DD : 13 au Charisme (barde, lignée), 10 à la Sagesse (Initié à la magie).
        Assert.Equal(
            [("bard", 13), ("high-elf", 13), ("magic-initiate", 10)],
            sheet.Spellcasting.Select(s => (s.Source, s.SaveDc)));
        Assert.Equal([new SpellSlotSheet(1, 2, null)], sheet.SpellSlots);
        Assert.Equal([new FeatSheet("magic-initiate", "Magic Initiate", "acolyte")], sheet.Feats);
    }

    [Fact]
    public void HumanMonk_UnarmoredDefenseAndAlertFromVersatility()
    {
        // For 12 (+1), Dex 17 (+3), Con 14 (+2), Int 10 (+0), Sag 14 (+2), Cha 8 (−1).
        var sheet = Sheet(ReferenceCharacters.HumanMonk);

        AssertAbilities(sheet, (12, 1, 3), (17, 3, 5), (14, 2, 2), (10, 0, 0), (14, 2, 2), (8, -1, -1));   // sauvegardes For et Dex
        Assert.Equal(new HitPointsSheet(10, null, null), sheet.HitPoints);                                   // d8 + Con 2

        // CA : Défense sans armure 10 + Dex 3 + Sag 2. Initiative : Dex 3 + Vigilant (bonus de maîtrise 2).
        // Mouvement sans armure n'arrive qu'au niveau 2 : vitesse 30.
        Assert.Equal((15, 5, 30), (sheet.ArmorClass, sheet.Initiative, sheet.Speed));

        AssertSkills(sheet, ("acrobatics", 5), ("athletics", 3), ("intimidation", 1), ("perception", 4), ("stealth", 5));
        Assert.Equal(14, sheet.PassivePerception);
        Assert.Equal(["gaming-set-playing-cards", "musical-instrument-flute"], sheet.Proficiencies.Tools);
        Assert.Empty(sheet.Proficiencies.Armor);
        Assert.Empty(sheet.WeaponMasteries);
        Assert.Equal([new FeatSheet("alert", "Alert", "human"), new FeatSheet("savage-attacker", "Savage Attacker", "soldier")], sheet.Feats);
        Assert.Contains(sheet.Features, f => f is { Slug: "unarmored-defense", Source: "monk", Applied: true });
    }

    [Fact]
    public void HalflingWizard_SpellbookPreparedSpellsAndMagicInitiate()
    {
        // For 8 (−1), Dex 14 (+2), Con 14 + 1 = 15 (+2), Int 15 + 2 = 17 (+3), Sag 12 (+1), Cha 8 (−1).
        var sheet = Sheet(ReferenceCharacters.HalflingWizard);

        AssertAbilities(sheet, (8, -1, -1), (14, 2, 2), (15, 2, 2), (17, 3, 5), (12, 1, 3), (8, -1, -1));  // sauvegardes Int et Sag
        Assert.Equal(new HitPointsSheet(8, null, null), sheet.HitPoints);                                    // d6 + Con 2
        Assert.Equal((12, 2, 30, CreatureSize.Small), (sheet.ArmorClass, sheet.Initiative, sheet.Speed, sheet.Size));

        // Arcanes et Histoire (sage), Investigation et Médecine (magicien).
        AssertSkills(sheet, ("arcana", 5), ("history", 5), ("investigation", 5), ("medicine", 3));
        Assert.Equal(11, sheet.PassivePerception);
        Assert.Equal(["calligraphers-supplies"], sheet.Proficiencies.Tools);

        // Deux sources, toutes deux à l'Intelligence : 8 + 2 + 3 = 13, attaque +5.
        var wizard = sheet.Spellcasting[0];
        Assert.Equal(("wizard", Ability.Intelligence, 13, 5), (wizard.Source, wizard.Ability, wizard.SaveDc, wizard.AttackBonus));
        Assert.Equal(["fire-bolt", "light", "mage-hand"], wizard.Cantrips);
        Assert.Equal(["mage-armor", "magic-missile", "shield", "sleep"], wizard.Spells);
        var magicInitiate = sheet.Spellcasting[1];
        Assert.Equal(("magic-initiate", Ability.Intelligence, 13), (magicInitiate.Source, magicInitiate.Ability, magicInitiate.SaveDc));
        Assert.Equal(["prestidigitation", "ray-of-frost"], magicInitiate.Cantrips);
        Assert.Equal(["find-familiar"], magicInitiate.Spells);
        Assert.Equal([new SpellSlotSheet(1, 2, null)], sheet.SpellSlots);
    }

    [Fact]
    public void Sheet_IsWrittenInTheContractFormat()
    {
        // Le format de la section 5.4 : camelCase, caractéristiques abrégées, énumérations en minuscules.
        var json = JsonSerializer.Serialize(Sheet(BuildJsonTests.ElfBardBuild), RulesJson.Options);

        Assert.Contains("\"abilities\":{\"str\":{\"score\":8,\"modifier\":-1,\"savingThrow\":-1,\"proficient\":false}", json, StringComparison.Ordinal);
        Assert.Contains("{\"slug\":\"acrobatics\",\"bonus\":2,\"proficient\":false,\"expertise\":false}", json, StringComparison.Ordinal);
        Assert.Contains("\"passivePerception\":12", json, StringComparison.Ordinal);
        Assert.Contains("\"size\":\"medium\"", json, StringComparison.Ordinal);
        Assert.Contains("{\"source\":\"magic-initiate\",\"ability\":\"wis\",\"saveDc\":10,\"attackBonus\":2", json, StringComparison.Ordinal);
    }

    /// <summary>Évalue le build (et l'état) ; un personnage de référence n'a aucune erreur.</summary>
    private static CharacterSheet Sheet(string buildJson, string? stateJson = null)
    {
        var build = JsonSerializer.Deserialize<CharacterBuild>(buildJson, RulesJson.Options)!;
        var state = stateJson is null ? null : JsonSerializer.Deserialize<CharacterState>(stateJson, RulesJson.Options);

        var evaluation = TestBuilds.Evaluate(build, state);

        Assert.Empty(evaluation.Errors);
        return evaluation.Sheet!;
    }

    /// <summary>Valeur, modificateur et sauvegarde, dans l'ordre For, Dex, Con, Int, Sag, Cha.</summary>
    private static void AssertAbilities(CharacterSheet sheet, params (int Score, int Modifier, int SavingThrow)[] expected)
    {
        Ability[] order = [Ability.Strength, Ability.Dexterity, Ability.Constitution, Ability.Intelligence, Ability.Wisdom, Ability.Charisma];
        Assert.Equal(expected, order.Select(a => (sheet.Abilities[a].Score, sheet.Abilities[a].Modifier, sheet.Abilities[a].SavingThrow)));
    }

    /// <summary>Les compétences maîtrisées, et elles seules, avec leur bonus.</summary>
    private static void AssertSkills(CharacterSheet sheet, params (string Slug, int Bonus)[] proficient)
    {
        Assert.Equal(proficient, sheet.Skills.Where(s => s.Proficient).Select(s => (s.Slug, s.Bonus)));
    }
}
