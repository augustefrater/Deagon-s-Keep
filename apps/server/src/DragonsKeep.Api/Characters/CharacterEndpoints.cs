using System.Security.Claims;
using DragonsKeep.Api.Auth;
using DragonsKeep.Api.Rules;
using DragonsKeep.Dice;
using DragonsKeep.Infrastructure;
using DragonsKeep.Infrastructure.Characters;
using DragonsKeep.Infrastructure.Rules;
using DragonsKeep.Rules.Characters;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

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
        group.MapPost("", CreateCharacterAsync)
            .WithSummary("Create a draft character with an empty build, on the current ruleset. "
                + "The signed-in user becomes its owner.")
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapGet("", ListMyCharactersAsync)
            .WithSummary("List the signed-in user's characters, most recently updated first.");
        group.MapGet("/{characterId:guid}", GetCharacterAsync)
            .WithSummary("Get a character with its computed sheet and errors. Its owner and the members of its campaign; "
                + "notes are returned to the owner only.")
            .RequireAuthorization(CharacterPolicies.View)
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPatch("/{characterId:guid}", UpdateCharacterAsync)
            .WithSummary("Rename a character or replace its notes. Owner only. Requires the version last read: "
                + "409 if the character has changed since.")
            .RequireAuthorization(CharacterPolicies.Own)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapDelete("/{characterId:guid}", DeleteCharacterAsync)
            .WithSummary("Delete a character permanently, draft or ready, and with it its place in a campaign. Owner only.")
            .RequireAuthorization(CharacterPolicies.Own)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPut("/{characterId:guid}/build", ReplaceBuildAsync)
            .WithSummary("Replace the build of a draft, at level 1. Saved even with errors, which are returned; "
                + "server-rolled values are kept from the stored build. Owner only, with the version last read.")
            .RequireAuthorization(CharacterPolicies.Own)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapPost("/{characterId:guid}/ability-rolls", RollAbilityScoresAsync)
            .WithSummary("Roll the 6 ability scores (4d6, keep the best 3) of a draft using the roll method. "
                + "Once only. Owner only.")
            .RequireAuthorization(CharacterPolicies.Own)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapPost("/{characterId:guid}/finalize", FinalizeCharacterAsync)
            .WithSummary("Finalize a draft whose build has no errors: it becomes ready, with full hit points and nothing "
                + "spent. The errors are returned by path otherwise. Owner only.")
            .RequireAuthorization(CharacterPolicies.Own)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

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

    /// <summary>
    /// Le personnage garde la version courante des règles, même quand une version plus récente est importée :
    /// son build est toujours validé contre elle.
    /// </summary>
    private static async Task<Results<Created<CharacterDetails>, ValidationProblem, ProblemHttpResult>> CreateCharacterAsync(
        CreateCharacterRequest request,
        ClaimsPrincipal principal,
        AppDbContext db,
        RulesetCache rulesets,
        CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        if (NameError(name) is { } nameError)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["name"] = [nameError] });
        }

        if (await db.RulesetVersions.CurrentIdAsync(cancellationToken) is not { } versionId)
        {
            return RulesEndpoints.NoRuleset();
        }

        // Le jeton peut encore être valide alors que le compte a été supprimé entre-temps.
        var userId = principal.GetUserId();
        if (!await db.Users.AnyAsync(u => u.Id == userId, cancellationToken))
        {
            return TypedResults.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Account not found.");
        }

        var character = new Character { OwnerId = userId, Name = name, RulesetVersionId = versionId };
        db.Characters.Add(character);
        // Version (xmin) est relue par l'INSERT ... RETURNING : la réponse la contient déjà.
        await db.SaveChangesAsync(cancellationToken);

        var details = await ToDetailsAsync(CharacterRow.From(character), db, rulesets, cancellationToken);
        return TypedResults.Created($"/api/characters/{character.Id}", details);
    }

    private static async Task<Ok<List<CharacterSummary>>> ListMyCharactersAsync(
        ClaimsPrincipal principal,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var userId = principal.GetUserId();

        // Une seule requête : la campagne vient d'une jointure à gauche. Le build est lu en entier pour en tirer
        // l'espèce et la classe : il est petit, et un joueur a peu de personnages.
        // Jointure explicite : Character n'a pas de navigation vers Campaign, inutile d'en ajouter une.
        var rows = await (
            from character in db.Characters
            where character.OwnerId == userId
            join campaign in db.Campaigns on character.CampaignId equals (Guid?)campaign.Id into campaigns
            from campaign in campaigns.DefaultIfEmpty()
            orderby character.UpdatedAt descending, character.Id descending
            select new
            {
                character.Id,
                character.Name,
                character.Status,
                character.Level,
                character.Build,
                Campaign = campaign == null ? null : new CharacterCampaign(campaign.Id, campaign.Name),
                character.UpdatedAt,
            })
            .ToListAsync(cancellationToken);

        return TypedResults.Ok(rows
            .Select(row => new CharacterSummary(
                row.Id,
                row.Name,
                row.Status,
                row.Level,
                row.Build.Species,
                // Une seule classe pour l'instant (pas de multiclassage).
                row.Build.Classes is [var firstClass, ..] ? firstClass.Class : null,
                row.Campaign,
                row.UpdatedAt))
            .ToList());
    }

    private static async Task<Results<Ok<CharacterDetails>, NotFound>> GetCharacterAsync(
        Guid characterId,
        HttpContext httpContext,
        AppDbContext db,
        RulesetCache rulesets,
        CancellationToken cancellationToken)
    {
        var isOwner = httpContext.GetCharacterAccess() == CharacterAccess.Owner;

        // isOwner est connu avant la requête : EF choisit la colonne à la traduction, et pour un autre utilisateur
        // le SQL sélectionne NULL au lieu de notes. Les notes ne quittent jamais la base pour lui.
        var character = await db.Characters
            .Where(c => c.Id == characterId)
            .Select(c => new CharacterRow(
                c.Id,
                c.Name,
                c.Status,
                c.Level,
                c.OwnerId,
                c.CampaignId,
                c.RulesetVersionId,
                c.Version,
                c.Build,
                c.State,
                isOwner ? c.Notes : null))
            .SingleOrDefaultAsync(cancellationToken);

        // Supprimé entre la vérification des droits et cette requête.
        if (character is null)
        {
            return TypedResults.NotFound();
        }

        return TypedResults.Ok(await ToDetailsAsync(character, db, rulesets, cancellationToken));
    }

    /// <summary>
    /// Écriture absolue : le client a modifié une version précise du personnage. Une version périmée donne 409, et le
    /// client recharge ; on n'écrase jamais une modification qu'il n'a pas vue.
    /// </summary>
    private static async Task<Results<Ok<CharacterDetails>, ValidationProblem, NotFound, ProblemHttpResult>> UpdateCharacterAsync(
        Guid characterId,
        UpdateCharacterRequest request,
        AppDbContext db,
        RulesetCache rulesets,
        CancellationToken cancellationToken)
    {
        var name = request.Name?.Trim();
        var errors = new Dictionary<string, string[]>();
        if (name is not null && NameError(name) is { } nameError)
        {
            errors["name"] = [nameError];
        }

        if (request.Notes is { Length: > Character.NotesMaxLength })
        {
            errors["notes"] = [$"The notes must contain at most {Character.NotesMaxLength} characters."];
        }

        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        // Entité suivie, notes comprises : la politique Own garantit que c'est le propriétaire.
        var character = await db.Characters.SingleOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null)
        {
            return TypedResults.NotFound();
        }

        // Cas courant : le client a lu une version antérieure.
        if (character.Version != request.Version)
        {
            return StaleVersion();
        }

        if (name is not null)
        {
            character.Name = name;
        }

        if (request.Notes is not null)
        {
            character.Notes = request.Notes;
        }

        try
        {
            // L'UPDATE porte « WHERE xmin = version lue » (IsRowVersion) : 0 ligne si une autre écriture est passée
            // entre la lecture ci-dessus et celle-ci. Rien n'est écrit si aucune valeur n'a changé.
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return StaleVersion();
        }

        return TypedResults.Ok(await ToDetailsAsync(CharacterRow.From(character), db, rulesets, cancellationToken));
    }

    private static async Task<Results<NoContent, NotFound>> DeleteCharacterAsync(
        Guid characterId,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        // Un seul DELETE SQL, sans charger le personnage. Pas de version exigée : supprimer ne dépend pas
        // de ce que le client a lu. Sa place dans une campagne disparaît avec la ligne.
        var deleted = await db.Characters
            .Where(c => c.Id == characterId)
            .ExecuteDeleteAsync(cancellationToken);

        // 0 ligne : supprimé entre la vérification des droits et cette requête.
        return deleted == 0 ? TypedResults.NotFound() : TypedResults.NoContent();
    }

    /// <summary>
    /// Écriture absolue, comme PATCH. Les erreurs du moteur n'empêchent pas l'enregistrement : un brouillon se
    /// construit étape par étape, et seule la finalisation exigera zéro erreur.
    /// </summary>
    private static async Task<Results<Ok<CharacterDetails>, ValidationProblem, NotFound, ProblemHttpResult>> ReplaceBuildAsync(
        Guid characterId,
        ReplaceBuildRequest request,
        AppDbContext db,
        RulesetCache rulesets,
        CancellationToken cancellationToken)
    {
        // Création au niveau 1 seulement (section 6.6). Le moteur accepte jusqu'au niveau 20 : evaluate et la
        // montée de niveau en ont besoin. Level reste donc 1 pour un brouillon : c'est level-up qui le réécrira.
        if (request.Build.Classes.Sum(c => c.Levels.Count) > 1)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["build.classes"] = ["A character is created at level 1: it gains levels once finalized."],
            });
        }

        var character = await db.Characters.SingleOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null)
        {
            return TypedResults.NotFound();
        }

        if (character.Status != CharacterStatus.Draft)
        {
            return NotADraft();
        }

        if (character.Version != request.Version)
        {
            return StaleVersion();
        }

        // Un nouveau record : EF voit le changement de référence et réécrit la colonne jsonb.
        character.Build = ServerManagedFields.KeepStored(request.Build, character.Build);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return StaleVersion();
        }

        return TypedResults.Ok(await ToDetailsAsync(CharacterRow.From(character), db, rulesets, cancellationToken));
    }

    /// <summary>
    /// Pas de version dans la requête : il n'y a rien à fusionner, on tire ou on refuse. La protection contre deux
    /// tirages vient de xmin : si deux requêtes lisent le build sans valeurs tirées, la seconde à écrire échoue (409).
    /// </summary>
    private static async Task<Results<Ok<AbilityRollsResponse>, NotFound, ProblemHttpResult>> RollAbilityScoresAsync(
        Guid characterId,
        AppDbContext db,
        IDiceRoller dice,
        CancellationToken cancellationToken)
    {
        var character = await db.Characters.SingleOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null)
        {
            return TypedResults.NotFound();
        }

        if (character.Status != CharacterStatus.Draft)
        {
            return NotADraft();
        }

        if (character.Build.AbilityScores is not { Method: AbilityScoreMethod.Roll } scores)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Choose the roll method for the ability scores before rolling.");
        }

        if (scores.Rolled is not null)
        {
            return AlreadyRolled();
        }

        var rolled = dice.RollAbilityScores();
        character.Build = character.Build with { AbilityScores = scores with { Rolled = rolled } };
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Une autre écriture est passée entre-temps, peut-être un autre tirage : celui-ci n'est pas gardé.
            return AlreadyRolled();
        }

        return TypedResults.Ok(new AbilityRollsResponse(rolled));
    }

    /// <summary>
    /// Pas de version dans la requête : on finalise le build stocké, validé ici même. S'il change entre cette lecture
    /// et l'écriture (PUT /build dans un autre onglet), xmin fait échouer l'écriture : 409, rien n'est finalisé.
    /// </summary>
    private static async Task<Results<Ok<CharacterDetails>, ValidationProblem, NotFound, ProblemHttpResult>> FinalizeCharacterAsync(
        Guid characterId,
        AppDbContext db,
        RulesetCache rulesets,
        CancellationToken cancellationToken)
    {
        var character = await db.Characters.SingleOrDefaultAsync(c => c.Id == characterId, cancellationToken);
        if (character is null)
        {
            return TypedResults.NotFound();
        }

        if (character.Status != CharacterStatus.Draft)
        {
            return NotADraft();
        }

        var ruleset = await rulesets.GetAsync(character.RulesetVersionId, db, cancellationToken);
        var evaluation = CharacterEvaluator.Evaluate(character.Build, state: null, ruleset);
        if (evaluation.Errors.Count > 0)
        {
            // Format habituel des 400 de l'API (champ → messages), avec le chemin du build pour champ. Les codes et
            // les options des choix sont déjà dans la réponse de PUT /build et de GET.
            return TypedResults.ValidationProblem(
                evaluation.Errors
                    .GroupBy(error => error.Path)
                    .ToDictionary(group => group.Key, group => group.Select(error => error.Message).ToArray()),
                title: "The character cannot be finalized until its build has no errors.");
        }

        var sheet = evaluation.Sheet
            ?? throw new InvalidOperationException("The engine returned no sheet for a build without errors.");

        // État initial (section 6.6) : PV au max, rien de dépensé, aucun état, inventaire vide, argent à 0.
        // Les valeurs par défaut de CharacterState donnent tout sauf les PV, qui viennent de la fiche.
        character.Status = CharacterStatus.Ready;
        character.Level = sheet.Level;
        character.State = new CharacterState { Hp = new HitPointsState { Current = sheet.HitPoints.Max } };
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return StaleVersion();
        }

        return TypedResults.Ok(await ToDetailsAsync(CharacterRow.From(character), db, rulesets, cancellationToken));
    }

    /// <summary>Le nom, déjà débarrassé de ses espaces : null s'il est valide.</summary>
    private static string? NameError(string name) => name.Length is 0 or > Character.NameMaxLength
        ? $"The character name must contain between 1 and {Character.NameMaxLength} characters."
        : null;

    private static ProblemHttpResult NotADraft() => TypedResults.Problem(
        statusCode: StatusCodes.Status409Conflict,
        title: "The character is finalized: its build can no longer change.");

    private static ProblemHttpResult AlreadyRolled() => TypedResults.Problem(
        statusCode: StatusCodes.Status409Conflict,
        title: "The ability scores have already been rolled for this character.");

    private static ProblemHttpResult StaleVersion() => TypedResults.Problem(
        statusCode: StatusCodes.Status409Conflict,
        title: "The character has changed since it was read. Reload it and try again.");

    /// <summary>
    /// La fiche n'est jamais stockée : elle est recalculée à chaque lecture, avec la version du personnage.
    /// Interne : le rattachement à une campagne (CampaignCharacterEndpoints) renvoie la même réponse.
    /// </summary>
    internal static async Task<CharacterDetails> ToDetailsAsync(
        CharacterRow character,
        AppDbContext db,
        RulesetCache rulesets,
        CancellationToken cancellationToken)
    {
        var ruleset = await rulesets.GetAsync(character.RulesetVersionId, db, cancellationToken);
        var evaluation = CharacterEvaluator.Evaluate(character.Build, character.State, ruleset);

        return new CharacterDetails(
            character.Id,
            character.Name,
            character.Status,
            character.Level,
            character.OwnerId,
            character.CampaignId,
            character.Version,
            character.Build,
            character.State,
            evaluation.Sheet,
            evaluation.Errors,
            character.Notes);
    }

    /// <summary>
    /// Les colonnes d'un personnage utiles à <see cref="CharacterDetails"/>, notes comprises seulement si elles ont
    /// été sélectionnées (propriétaire). Une projection plutôt que l'entité : l'entité chargerait toujours les notes.
    /// </summary>
    internal sealed record CharacterRow(
        Guid Id,
        string Name,
        CharacterStatus Status,
        int Level,
        Guid OwnerId,
        Guid? CampaignId,
        Guid RulesetVersionId,
        uint Version,
        CharacterBuild Build,
        CharacterState? State,
        string? Notes)
    {
        /// <summary>Un personnage que l'utilisateur vient de créer : il en est le propriétaire, notes comprises.</summary>
        public static CharacterRow From(Character character) => new(
            character.Id,
            character.Name,
            character.Status,
            character.Level,
            character.OwnerId,
            character.CampaignId,
            character.RulesetVersionId,
            character.Version,
            character.Build,
            character.State,
            character.Notes);
    }
}
