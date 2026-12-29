using System.Net;
using System.Net.Http.Json;
using System.Text;
using DragonsKeep.Api.Tests.Infrastructure;
using DragonsKeep.Infrastructure;
using DragonsKeep.Rules;
using DragonsKeep.Rules.Characters;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DragonsKeep.Api.Tests;

/// <summary>
/// POST /api/characters/evaluate : le moteur derrière l'API, sur le SRD importé. Les règles elles-mêmes sont
/// testées dans DragonsKeep.Rules.Tests ; ici, le contrat HTTP, la lecture stricte du build et le chargement
/// des règles depuis la base.
/// </summary>
[Collection(ApiCollectionDefinition.Name)]
public sealed class CharacterEvaluateTests(ApiFactory factory)
{
    /// <summary>L'exemple de build de la section 4.3 de la doc : une barde elfe acolyte de niveau 1, sans erreur.</summary>
    private const string ElfBardBuild = """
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

    [Fact]
    public async Task Evaluate_RequiresSignedInUser()
    {
        var response = await factory.CreateClient().PostAsync("/api/characters/evaluate", Json($$"""{ "build": {{ElfBardBuild}} }"""));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task DocumentExample_GivesTheSheetWithoutErrors()
    {
        var client = await SignedInClientWithSrdAsync();

        var evaluation = await EvaluateAsync(client, ElfBardBuild);

        Assert.Empty(evaluation.Errors);
        var sheet = evaluation.Sheet!;
        Assert.Equal((1, 9, 12, 12), (sheet.Level, sheet.HitPoints.Max, sheet.ArmorClass, sheet.PassivePerception));
        Assert.Equal([("bard", 13), ("high-elf", 13), ("magic-initiate", 10)], sheet.Spellcasting.Select(s => (s.Source, s.SaveDc)));
    }

    [Fact]
    public async Task EmptyBuild_GivesNoSheetAndTheChoicesToMake()
    {
        var client = await SignedInClientWithSrdAsync();

        var evaluation = await EvaluateAsync(client, """{ "schemaVersion": 1 }""");

        Assert.Null(evaluation.Sheet);
        var species = evaluation.Errors[0];
        Assert.Equal(("species", CharacterErrorCodes.ChoiceMissing), (species.Path, species.Code));
        Assert.Contains("elf", species.Options!);
    }

    [Fact]
    public async Task ChoiceOfTheWrongShape_IsABuildError_NotABadRequest()
    {
        // La forme d'une valeur de choix dépend des données : c'est le moteur qui la juge, pas le désérialiseur.
        var client = await SignedInClientWithSrdAsync();

        var evaluation = await EvaluateAsync(client, ElfBardBuild.Replace("\"skills\": [\"perception\"]", "\"skills\": 3", StringComparison.Ordinal));

        var error = Assert.Single(evaluation.Errors);
        Assert.Equal(("speciesChoices.skills", CharacterErrorCodes.ChoiceInvalid), (error.Path, error.Code));
    }

    [Theory]
    [InlineData("""{ "build": { "schemaVersion": 1, "speices": "elf" } }""")]                               // faute de frappe
    [InlineData("""{ "build": { "classes": [{ "class": "bard", "subclass": "college-of-lore" }] } }""")]    // champ retiré du format
    [InlineData("""{ "build": { "abilityScores": { "method": "roll-twice", "base": {} } } }""")]            // méthode inconnue
    [InlineData("""{ }""")]                                                                                 // build absent
    public async Task MalformedBuild_IsABadRequest(string body)
    {
        var client = await SignedInClientWithSrdAsync();

        var response = await client.PostAsync("/api/characters/evaluate", Json(body));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Evaluate_SavesNothing()
    {
        var client = await SignedInClientWithSrdAsync();
        var before = await CountCharactersAsync();

        await EvaluateAsync(client, ElfBardBuild);

        Assert.Equal(before, await CountCharactersAsync());
    }

    private async Task<HttpClient> SignedInClientWithSrdAsync()
    {
        await factory.ImportSrdAsync();
        return (await factory.CreateSignedInUserAsync()).Client;
    }

    /// <summary>
    /// Relu avec les options strictes du moteur : un champ de la réponse absent du contrat (CharacterEvaluation)
    /// ferait échouer la lecture.
    /// </summary>
    private static async Task<CharacterEvaluation> EvaluateAsync(HttpClient client, string build)
    {
        var response = await client.PostAsync("/api/characters/evaluate", Json($$"""{ "build": {{build}} }"""));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CharacterEvaluation>(RulesJson.Options))!;
    }

    private static StringContent Json(string json) => new(json, Encoding.UTF8, "application/json");

    private async Task<int> CountCharactersAsync()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<AppDbContext>().Characters.CountAsync();
    }
}
