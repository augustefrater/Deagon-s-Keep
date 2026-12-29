using System.Text.Json;
using DragonsKeep.Infrastructure;
using DragonsKeep.Infrastructure.Rules;
using DragonsKeep.Rules.Definitions;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DragonsKeep.Api.Rules;

/// <summary>
/// Contenu des règles de la version courante, en lecture seule. Les réponses sont les définitions de
/// DragonsKeep.Rules elles-mêmes : le même JSON que les colonnes jsonb, et un client TypeScript typé.
/// </summary>
public static class RulesEndpoints
{
    /// <summary>
    /// Catégories de dons par leur nom JSON (« fightingStyle »). La liaison d'un enum en query ne convient pas :
    /// elle distingue la casse (« fightingStyle » refusé, « FightingStyle » accepté) et accepte un nombre.
    /// </summary>
    private static readonly Dictionary<string, FeatCategory> _featCategories = Enum.GetValues<FeatCategory>()
        .ToDictionary(c => JsonNamingPolicy.CamelCase.ConvertName(c.ToString()), StringComparer.Ordinal);

    public static IEndpointRouteBuilder MapRulesEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/rules")
            .WithTags("Rules")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/version", GetVersionAsync)
            .WithSummary("Get the current ruleset version and its CC BY 4.0 attribution, which the client must display.");

        // Tables de quelques dizaines de lignes au plus : la liste complète, sans filtre ni pagination.
        group.MapGet("/species", (AppDbContext db) => ListAsync(db, db.Species))
            .WithSummary("List the species of the current ruleset.");
        group.MapGet("/classes", (AppDbContext db) => ListAsync(db, db.Classes))
            .WithSummary("List the classes of the current ruleset, with their level tables and subclasses.");
        group.MapGet("/backgrounds", (AppDbContext db) => ListAsync(db, db.Backgrounds))
            .WithSummary("List the backgrounds of the current ruleset.");
        group.MapGet("/skills", (AppDbContext db) => ListAsync(db, db.Skills))
            .WithSummary("List the skills of the current ruleset.");
        group.MapGet("/languages", (AppDbContext db) => ListAsync(db, db.Languages))
            .WithSummary("List the languages of the current ruleset.");
        group.MapGet("/conditions", (AppDbContext db) => ListAsync(db, db.Conditions))
            .WithSummary("List the conditions of the current ruleset.");

        group.MapGet("/spells", ListSpellsAsync)
            .WithSummary("List the spells of the current ruleset, optionally of one class list and one level (0 for cantrips).")
            .ProducesValidationProblem();
        group.MapGet("/items", (string? category, AppDbContext db) =>
                ListAsync(db, category is null ? db.Items : db.Items.Where(i => i.Category == category)))
            .WithSummary("List the items of the current ruleset, optionally of one category (weapon, armor, adventuring-gear…).");
        group.MapGet("/feats", ListFeatsAsync)
            .WithSummary("List the feats of the current ruleset, optionally of one category: origin, general, fightingStyle or epicBoon.")
            .ProducesValidationProblem();

        return routes;
    }

    private static async Task<Results<Ok<RulesetVersionResponse>, ProblemHttpResult>> GetVersionAsync(AppDbContext db)
    {
        var id = await db.RulesetVersions.CurrentIdAsync();
        var version = await db.RulesetVersions
            .Where(v => v.Id == id)
            .Select(v => new RulesetVersionResponse(v.Id, v.Source, v.Attribution, v.ImportedAt))
            .SingleOrDefaultAsync();
        return version is null ? NoRuleset() : TypedResults.Ok(version);
    }

    private static async Task<Results<Ok<List<SpellDefinition>>, ProblemHttpResult, ValidationProblem>> ListSpellsAsync(
        [FromQuery(Name = "class")] string? classSlug,
        int? level,
        AppDbContext db)
    {
        if (level is < 0 or > 9)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["level"] = ["The spell level must be between 0 (cantrips) and 9."],
            });
        }

        var spells = db.Spells.AsQueryable();
        if (classSlug is not null)
        {
            // class_slugs est un text[] : Contains devient « = ANY (class_slugs) ».
            spells = spells.Where(s => s.ClassSlugs.Contains(classSlug));
        }

        if (level is not null)
        {
            spells = spells.Where(s => s.Level == level);
        }

        return await QueryAsync(db, spells) is { } list ? TypedResults.Ok(list) : NoRuleset();
    }

    private static async Task<Results<Ok<List<FeatDefinition>>, ProblemHttpResult, ValidationProblem>> ListFeatsAsync(
        string? category,
        AppDbContext db)
    {
        var feats = db.Feats.AsQueryable();
        if (category is not null)
        {
            if (!_featCategories.TryGetValue(category, out var featCategory))
            {
                return TypedResults.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["category"] = [$"The feat category must be one of: {string.Join(", ", _featCategories.Keys)}."],
                });
            }

            feats = feats.Where(f => f.Category == featCategory);
        }

        return await QueryAsync(db, feats) is { } list ? TypedResults.Ok(list) : NoRuleset();
    }

    private static async Task<Results<Ok<List<TDefinition>>, ProblemHttpResult>> ListAsync<TDefinition>(
        AppDbContext db,
        IQueryable<RulesEntry<TDefinition>> entries)
        where TDefinition : RulesDefinition =>
        await QueryAsync(db, entries) is { } list ? TypedResults.Ok(list) : NoRuleset();

    /// <summary>
    /// Les définitions de la version courante, par nom ; null si aucune version n'est importée.
    /// IQueryable est covariant : db.Species, une IQueryable&lt;SpeciesEntry&gt;, est aussi une
    /// IQueryable&lt;RulesEntry&lt;SpeciesDefinition&gt;&gt;.
    /// </summary>
    private static async Task<List<TDefinition>?> QueryAsync<TDefinition>(
        AppDbContext db,
        IQueryable<RulesEntry<TDefinition>> entries)
        where TDefinition : RulesDefinition
    {
        var version = await db.RulesetVersions.CurrentIdAsync();
        if (version is null)
        {
            return null;
        }

        return await entries
            .Where(e => e.RulesetVersionId == version)
            .OrderBy(e => e.Name)
            .Select(e => e.Data)
            .ToListAsync();
    }

    // Base neuve, ou import du SRD pas encore lancé : rien à servir.
    /// <summary>Aucune version importée : 404 plutôt qu'une réponse vide qui ferait croire à un SRD vide.</summary>
    internal static ProblemHttpResult NoRuleset() => TypedResults.Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "No ruleset version has been imported.",
        detail: "Run the SRD import (docker compose up, or dotnet run --project src/DragonsKeep.SrdImport).");
}
