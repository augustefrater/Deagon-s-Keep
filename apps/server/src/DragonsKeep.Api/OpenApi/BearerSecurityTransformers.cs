using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace DragonsKeep.Api.OpenApi;

/// <summary>
/// Déclare l'authentification bearer dans le document OpenAPI : Swagger UI affiche alors
/// le bouton « Authorize » et envoie le jeton sur les routes protégées.
/// </summary>
internal static class BearerSecurityTransformers
{
    private const string SchemeId = "Bearer";

    public static OpenApiOptions AddBearerSecurity(this OpenApiOptions options)
    {
        // Le schéma de sécurité, déclaré une fois dans le document.
        options.AddDocumentTransformer((document, _, _) =>
        {
            document.Components ??= new OpenApiComponents();
            document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
            document.Components.SecuritySchemes[SchemeId] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                Description = "Access token returned by POST /api/auth/login (field accessToken).",
            };
            return Task.CompletedTask;
        });

        // L'exigence de sécurité, ajoutée seulement aux routes qui demandent une authentification.
        options.AddOperationTransformer((operation, context, _) =>
        {
            var requiresAuthorization = context.Description.ActionDescriptor.EndpointMetadata
                .OfType<IAuthorizeData>()
                .Any();
            if (requiresAuthorization)
            {
                operation.Security ??= [];
                operation.Security.Add(new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference(SchemeId, context.Document)] = [],
                });
            }

            return Task.CompletedTask;
        });

        return options;
    }
}
