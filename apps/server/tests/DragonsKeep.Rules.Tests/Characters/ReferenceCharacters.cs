namespace DragonsKeep.Rules.Tests.Characters;

/// <summary>
/// Les personnages de référence de l'étape 4B, au format JSON que le front envoie. La barde elfe acolyte est
/// l'exemple de la section 4.3 (<see cref="BuildJsonTests.ElfBardBuild"/>). Les valeurs attendues sont calculées
/// à la main dans <see cref="ReferenceCharacterTests"/>.
/// </summary>
internal static class ReferenceCharacters
{
    /// <summary>
    /// Guerrier nain soldat de niveau 3 (Champion), style de combat Défense. Tableau standard :
    /// For 15, Dex 12, Con 14, Int 8, Sag 13, Cha 10 ; soldat +2 For, +1 Con.
    /// </summary>
    public const string DwarfFighter = """
        {
          "schemaVersion": 1,
          "species": "dwarf",
          "background": "soldier",
          "backgroundChoices": { "abilityBonuses": { "str": 2, "con": 1 }, "tools": "gaming-set-dice" },
          "languages": ["dwarvish", "giant"],
          "abilityScores": { "method": "standard-array", "base": { "str": 15, "dex": 12, "con": 14, "int": 8, "wis": 13, "cha": 10 } },
          "classes": [{
            "class": "fighter",
            "levels": [
              {
                "level": 1,
                "hitPoints": { "method": "max" },
                "choices": {
                  "skills": ["perception", "survival"],
                  "fightingStyle": { "feat": "defense" },
                  "weaponMasteries": ["longsword", "handaxe", "shortbow"]
                }
              },
              { "level": 2, "hitPoints": { "method": "average" } },
              { "level": 3, "hitPoints": { "method": "average" }, "choices": { "subclass": "champion" } }
            ]
          }]
        }
        """;

    /// <summary>Le nain porte une cotte de mailles et un bouclier ; son épée longue est rangée.</summary>
    public const string DwarfFighterState = """
        {
          "schemaVersion": 1,
          "hp": { "current": 31, "temporary": 0 },
          "inventory": [
            { "id": "0193f0a0-0000-7000-8000-000000000001", "item": "chain-mail", "quantity": 1, "equipped": true },
            { "id": "0193f0a0-0000-7000-8000-000000000002", "item": "shield", "quantity": 1, "equipped": true },
            { "id": "0193f0a0-0000-7000-8000-000000000003", "item": "longsword", "quantity": 1, "equipped": false }
          ],
          "money": { "gp": 10 }
        }
        """;

    /// <summary>
    /// Moine humain soldat de niveau 1 : Polyvalence (Perception) avec le don Vigilant. Tableau standard :
    /// For 12, Dex 15, Con 13, Int 10, Sag 14, Cha 8 ; soldat +2 Dex, +1 Con.
    /// </summary>
    public const string HumanMonk = """
        {
          "schemaVersion": 1,
          "species": "human",
          "speciesChoices": { "skills": ["perception"], "originFeat": { "feat": "alert" }, "size": "medium" },
          "background": "soldier",
          "backgroundChoices": { "abilityBonuses": { "dex": 2, "con": 1 }, "tools": "gaming-set-playing-cards" },
          "languages": ["elvish", "halfling"],
          "abilityScores": { "method": "standard-array", "base": { "str": 12, "dex": 15, "con": 13, "int": 10, "wis": 14, "cha": 8 } },
          "classes": [{
            "class": "monk",
            "levels": [{
              "level": 1,
              "hitPoints": { "method": "max" },
              "choices": { "skills": ["acrobatics", "stealth"], "tools": "musical-instrument-flute" }
            }]
          }]
        }
        """;

    /// <summary>
    /// Magicien halfelin sage de niveau 1 : Initié à la magie (magicien) avec l'Intelligence. Achat de points :
    /// For 8 (0), Dex 14 (7), Con 14 (7), Int 15 (9), Sag 12 (4), Cha 8 (0) = 27 ; sage +2 Int, +1 Con.
    /// </summary>
    public const string HalflingWizard = """
        {
          "schemaVersion": 1,
          "species": "halfling",
          "background": "sage",
          "backgroundChoices": {
            "abilityBonuses": { "int": 2, "con": 1 },
            "originFeat": {
              "choices": { "spellcastingAbility": "int", "cantrips": ["prestidigitation", "ray-of-frost"], "spell": "find-familiar" }
            }
          },
          "languages": ["halfling", "gnomish"],
          "abilityScores": { "method": "point-buy", "base": { "str": 8, "dex": 14, "con": 14, "int": 15, "wis": 12, "cha": 8 } },
          "classes": [{
            "class": "wizard",
            "preparedSpells": ["mage-armor", "magic-missile", "shield", "sleep"],
            "spellbook": ["burning-hands", "detect-magic", "mage-armor", "magic-missile", "shield", "sleep"],
            "levels": [{
              "level": 1,
              "hitPoints": { "method": "max" },
              "choices": { "skills": ["investigation", "medicine"], "cantrips": ["fire-bolt", "light", "mage-hand"] }
            }]
          }]
        }
        """;
}
