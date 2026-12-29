using System.Net;
using System.Net.Http.Json;
using DragonsKeep.Api.Characters;
using DragonsKeep.Infrastructure;
using DragonsKeep.Infrastructure.Characters;
using DragonsKeep.Rules;
using Microsoft.Extensions.DependencyInjection;

namespace DragonsKeep.Api.Tests.Infrastructure;

internal static class CharacterHelpers
{
    /// <summary>L'exemple de build de la section 4.3 de la doc : une barde elfe acolyte de niveau 1, sans erreur.</summary>
    public const string ElfBardBuild = """
        {
          "schemaVersion": 1,
          "species": "elf",
          "speciesChoices": { "lineage": "high-elf", "lineageSpellcastingAbility": "cha", "skills": ["perception"] },
          "background": "acolyte",
          "backgroundChoices": {
            "abilityBonuses": { "cha": 2, "wis": 1 },
            "originFeat": {
              "feat": "magic-initiate",
              "choices": { "spellcastingAbility": "wis", "cantrips": ["guidance", "sacred-flame"], "spell": "bless" }
            }
          },
          "languages": ["elvish", "dwarvish"],
          "abilityScores": { "method": "point-buy", "base": { "str": 8, "dex": 14, "con": 13, "int": 12, "wis": 10, "cha": 15 } },
          "classes": [{
            "class": "bard",
            "preparedSpells": ["healing-word", "charm-person", "thunderwave", "faerie-fire"],
            "levels": [{
              "level": 1,
              "hitPoints": { "method": "max" },
              "choices": {
                "skills": ["deception", "performance", "persuasion"],
                "tools": ["musical-instrument-lute", "musical-instrument-flute", "musical-instrument-drum"],
                "cantrips": ["vicious-mockery", "dancing-lights"]
              }
            }]
          }]
        }
        """;

    /// <summary>Crée un personnage via l'API : un brouillon au build vide, sur la version courante des règles.</summary>
    public static async Task<CharacterDetails> CreateCharacterAsync(this SignedInUser owner, string name = "Test Character")
    {
        var response = await owner.Client.PostAsJsonAsync("/api/characters", new { name });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.ReadCharacterAsync();
    }

    /// <summary>
    /// Relu avec les options strictes du moteur : un champ de la réponse absent du contrat (CharacterDetails)
    /// ferait échouer la lecture.
    /// </summary>
    public static async Task<CharacterDetails> ReadCharacterAsync(this HttpResponseMessage response)
    {
        var character = await response.Content.ReadFromJsonAsync<CharacterDetails>(RulesJson.Options);
        return character ?? throw new InvalidOperationException("Empty character response.");
    }

    /// <summary>
    /// Modifie un personnage directement en base, pour préparer un cas que les routes ne permettent pas encore
    /// (rattachement à une campagne, notes, build complet).
    /// </summary>
    public static async Task UpdateCharacterAsync(this ApiFactory factory, Guid characterId, Action<Character> update)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var character = await db.Characters.FindAsync(characterId)
            ?? throw new InvalidOperationException($"No character {characterId}.");
        update(character);
        await db.SaveChangesAsync();
    }
}
