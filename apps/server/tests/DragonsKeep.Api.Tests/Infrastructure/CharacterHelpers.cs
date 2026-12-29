using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DragonsKeep.Api.Characters;
using DragonsKeep.Infrastructure;
using DragonsKeep.Infrastructure.Characters;
using DragonsKeep.Rules;
using DragonsKeep.Rules.Characters;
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

    public static CharacterBuild ElfBard() => JsonSerializer.Deserialize<CharacterBuild>(ElfBardBuild, RulesJson.Options)!;

    /// <summary>Crée un personnage via l'API : un brouillon au build vide, sur la version courante des règles.</summary>
    public static async Task<CharacterDetails> CreateCharacterAsync(this SignedInUser owner, string name = "Test Character")
    {
        var response = await owner.Client.PostAsJsonAsync("/api/characters", new { name });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.ReadCharacterAsync();
    }

    /// <summary>Le parcours de création par l'API : brouillon, build de la barde de l'exemple, finalisation.</summary>
    public static async Task<CharacterDetails> CreateReadyCharacterAsync(this SignedInUser owner, string name = "Test Character")
    {
        var draft = await owner.CreateCharacterAsync(name);
        (await owner.PutBuildAsync(draft.Id, ElfBard(), draft.Version)).EnsureSuccessStatusCode();
        var response = await owner.Client.PostAsync($"/api/characters/{draft.Id}/finalize", content: null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.ReadCharacterAsync();
    }

    /// <summary>POST /api/campaigns/{campaignId}/characters, sans vérifier la réponse.</summary>
    public static Task<HttpResponseMessage> AttachAsync(this SignedInUser user, Guid campaignId, Guid characterId) =>
        user.Client.PostAsJsonAsync($"/api/campaigns/{campaignId}/characters", new { characterId });

    /// <summary>GET /api/characters/{id}, qui doit répondre 200.</summary>
    public static async Task<CharacterDetails> GetCharacterAsync(this SignedInUser viewer, Guid characterId)
    {
        var response = await viewer.Client.GetAsync($"/api/characters/{characterId}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.ReadCharacterAsync();
    }

    /// <summary>PUT /api/characters/{id}/build, le build écrit avec les options du moteur (le format du JSON stocké).</summary>
    public static Task<HttpResponseMessage> PutBuildAsync(this SignedInUser user, Guid characterId, CharacterBuild build, uint version) =>
        user.Client.PutAsJsonAsync($"/api/characters/{characterId}/build", new { build, version }, RulesJson.Options);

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
