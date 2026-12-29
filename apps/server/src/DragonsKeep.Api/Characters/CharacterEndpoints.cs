using DragonsKeep.Api.Rules;
using DragonsKeep.Infrastructure;
using DragonsKeep.Infrastructure.Rules;
using DragonsKeep.Rules.Characters;
using Microsoft.AspNetCore.Http.HttpResults;

namespace DragonsKeep.Api.Characters;

/// <summary>
/// Personnages : le moteur (DragonsKeep.Rules) calcule la fiche et les erreurs, l'API charge, enregistre
/// et contrôle l'accès. Aucune règle de jeu n'est écrite ici.
/// </summary>
public static class CharacterEndpoints
{
    public static IEndpointRouteBuilder MapCharacterEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/characters")
            .WithTags("Characters")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("/evaluate", EvaluateAsync)
            .WithSummary("Evaluate a build against the current ruleset without saving anything: the sheet, "
                + "or null if the build is too incomplete, and the errors, missing choices listing their options.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return routes;
    }

    /// <summary>
    /// Avec la version courante : sans personnage, il n'y a pas d'autre version. Les champs que le serveur
    /// gère (valeurs tirées) sont pris tels quels : rien n'est enregistré, c'est un aperçu.
    /// </summary>
    private static async Task<Results<Ok<CharacterEvaluation>, ProblemHttpResult>> EvaluateAsync(
        EvaluateCharacterRequest request,
        AppDbContext db,
        RulesetCache rulesets,
        CancellationToken cancellationToken)
    {
        if (await db.RulesetVersions.CurrentIdAsync(cancellationToken) is not { } versionId)
        {
            return RulesEndpoints.NoRuleset();
        }

        var ruleset = await rulesets.GetAsync(versionId, db, cancellationToken);
        return TypedResults.Ok(CharacterEvaluator.Evaluate(request.Build, state: null, ruleset));
    }
}
