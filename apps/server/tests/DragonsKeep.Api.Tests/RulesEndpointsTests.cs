using System.Net;
using System.Net.Http.Json;
using DragonsKeep.Api.Rules;
using DragonsKeep.Api.Tests.Infrastructure;
using DragonsKeep.Infrastructure;
using DragonsKeep.Infrastructure.Rules;
using DragonsKeep.Rules;
using DragonsKeep.Rules.Definitions;
using DragonsKeep.SrdImport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DragonsKeep.Api.Tests;

/// <summary>
/// Routes GET /api/rules. La version courante peut être une copie modifiée importée par SrdImporterTests
/// (nom d'une compétence changé) : les tests ne vérifient que ce que toutes les copies ont en commun.
/// </summary>
[Collection(ApiCollectionDefinition.Name)]
public sealed class RulesEndpointsTests(ApiFactory factory)
{
    [Fact]
    public async Task Rules_RequireSignedInUser()
    {
        var response = await factory.CreateClient().GetAsync("/api/rules/species");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Version_ReturnsCurrentVersionWithAttribution()
    {
        var client = await SignedInClientWithSrdAsync();

        var version = await client.GetFromJsonAsync<RulesetVersionResponse>("/api/rules/version", ApiJson.Options);

        Assert.Equal(await CurrentVersionAsync(), version!.Id);
        Assert.Equal(SrdImporter.Source, version.Source);
        Assert.Equal(SrdImporter.Attribution, version.Attribution);
    }

    [Fact]
    public async Task Species_ReturnsDefinitionsInTheRulesFormat()
    {
        var client = await SignedInClientWithSrdAsync();

        // Relu avec les options strictes du format des règles (champ inconnu refusé) : l'API renvoie
        // exactement le format des colonnes jsonb, effets polymorphes compris.
        var species = await client.GetFromJsonAsync<List<SpeciesDefinition>>("/api/rules/species", RulesJson.Options);

        Assert.Equal(9, species!.Count);
        Assert.Equal(species.Select(s => s.Name).Order(StringComparer.Ordinal), species.Select(s => s.Name));
        var toughness = species.Single(s => s.Slug == "dwarf").Traits.Single(t => t.Slug == "dwarven-toughness");
        Assert.IsType<ModifierEffect>(Assert.Single(toughness.Effects));
    }

    [Theory]
    [InlineData("classes", 12)]
    [InlineData("backgrounds", 4)]
    [InlineData("skills", 18)]
    [InlineData("languages", 19)]
    [InlineData("conditions", 15)]
    public async Task List_ReturnsWholeTable(string table, int count)
    {
        var client = await SignedInClientWithSrdAsync();

        var response = await client.GetAsync($"/api/rules/{table}");

        response.EnsureSuccessStatusCode();
        var definitions = await response.Content.ReadFromJsonAsync<List<System.Text.Json.Nodes.JsonObject>>(ApiJson.Options);
        Assert.Equal(count, definitions!.Count);
    }

    [Fact]
    public async Task Spells_FilterByClassAndLevel()
    {
        var client = await SignedInClientWithSrdAsync();

        var bardCantrips = await client.GetFromJsonAsync<List<SpellDefinition>>("/api/rules/spells?class=bard&level=0", RulesJson.Options);
        var all = await client.GetFromJsonAsync<List<SpellDefinition>>("/api/rules/spells", RulesJson.Options);

        Assert.NotEmpty(bardCantrips!);
        Assert.All(bardCantrips!, s => Assert.Equal(0, s.Level));
        Assert.All(bardCantrips!, s => Assert.Contains("bard", s.Classes));
        Assert.Contains(bardCantrips!, s => s.Slug == "vicious-mockery");
        Assert.Equal(339, all!.Count);
    }

    [Theory]
    [InlineData("/api/rules/spells?level=10", "level")]
    [InlineData("/api/rules/feats?category=7", "category")]
    [InlineData("/api/rules/feats?category=FightingStyle", "category")]
    [InlineData("/api/rules/feats?category=legendary", "category")]
    public async Task List_WithOutOfRangeFilter_ReturnsValidationProblem(string url, string field)
    {
        var client = await SignedInClientWithSrdAsync();

        var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains($"\"{field}\"", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Feats_FilterByCategoryInCamelCase()
    {
        var client = await SignedInClientWithSrdAsync();

        var fightingStyles = await client.GetFromJsonAsync<List<FeatDefinition>>("/api/rules/feats?category=fightingStyle", RulesJson.Options);
        var origin = await client.GetFromJsonAsync<List<FeatDefinition>>("/api/rules/feats?category=origin", RulesJson.Options);

        Assert.Equal(["archery", "defense", "great-weapon-fighting", "two-weapon-fighting"], fightingStyles!.Select(f => f.Slug));
        Assert.Equal(["alert", "magic-initiate", "savage-attacker", "skilled"], origin!.Select(f => f.Slug));
    }

    [Fact]
    public async Task Items_FilterByCategory()
    {
        var client = await SignedInClientWithSrdAsync();

        var armor = await client.GetFromJsonAsync<List<ItemDefinition>>("/api/rules/items?category=armor", RulesJson.Options);

        Assert.NotEmpty(armor!);
        Assert.All(armor!, i => Assert.NotNull(i.Armor));
    }

    /// <summary>Le SRD est importé (ou l'était déjà) : il existe une version courante avec tout son contenu.</summary>
    private async Task<HttpClient> SignedInClientWithSrdAsync()
    {
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await new SrdImporter(db, TimeProvider.System).ImportAsync(SrdFiles.Repository);
        }

        return (await factory.CreateSignedInUserAsync()).Client;
    }

    private async Task<Guid?> CurrentVersionAsync()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<AppDbContext>().RulesetVersions.CurrentIdAsync();
    }
}
