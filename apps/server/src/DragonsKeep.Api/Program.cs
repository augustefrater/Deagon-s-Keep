using System.Text.Json;
using System.Text.Json.Serialization;
using DragonsKeep.Api.Account;
using DragonsKeep.Api.Auth;
using DragonsKeep.Api.Authorization;
using DragonsKeep.Api.Campaigns;
using DragonsKeep.Api.Characters;
using DragonsKeep.Api.OpenApi;
using DragonsKeep.Api.Rules;
using DragonsKeep.Dice;
using DragonsKeep.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi(options => options.AddBearerSecurity());

// Toutes les erreurs (400, 401, 404, 500...) sont renvoyées au format standard ProblemDetails (RFC 9457).
builder.Services.AddProblemDetails();

builder.Services.ConfigureHttpJsonOptions(options =>
{
    // Un champ non nullable absent ou null dans le JSON reçu donne un 400,
    // au lieu d'un null qui passerait inaperçu jusqu'à une NullReferenceException.
    options.SerializerOptions.RespectNullableAnnotations = true;
    options.SerializerOptions.RespectRequiredConstructorParameters = true;
    // Enums en texte camelCase (ex. CampaignRole.Gm → "gm"), comme en base, plutôt qu'en entier.
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
});

builder.Services.AddAppDatabase();
builder.Services.AddAppAuthentication();
builder.Services.AddCampaignAuthorization();
builder.Services.AddCharacterAuthorization();
// Un seul gestionnaire de résultat pour toute l'application : une campagne ou un personnage invisible
// pour l'utilisateur répond 404 au lieu de 403, comme s'il n'existait pas.
builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, NotFoundAuthorizationResultHandler>();
builder.Services.AddJoinRateLimiting();

// Les règles d'une version, gardées en mémoire pour évaluer les personnages (une version ne change jamais).
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<RulesetCache>();
// Tous les tirages du serveur passent par IDiceRoller : les tests peuvent la remplacer par des valeurs fixées.
builder.Services.AddSingleton<IDiceRoller, CryptoDiceRoller>();

// Le front web n'est pas servi depuis le même site que l'API : on autorise explicitement son origine.
// Les jetons passent dans l'en-tête Authorization (pas de cookie), donc AllowCredentials est inutile.
// L'application mobile, client natif, n'est pas soumise à CORS.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(allowedOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()));

var app = builder.Build();

// Activé en développement et dans le conteneur de démo uniquement (Database__MigrateOnStartup=true).
// En production, les migrations sont appliquées explicitement, avant le déploiement.
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
}

app.UseExceptionHandler(new ExceptionHandlerOptions
{
    // En développement, les Minimal APIs lèvent une BadHttpRequestException pour un corps JSON invalide
    // (en production, elles répondent 400 directement) : on garde son code (400) au lieu d'un 500.
    StatusCodeSelector = exception => exception is BadHttpRequestException badRequest
        ? badRequest.StatusCode
        : StatusCodes.Status500InternalServerError,
});
// Donne un corps ProblemDetails aux réponses d'erreur vides (ex. 401 sans jeton).
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    // Swagger UI sur /swagger, alimenté par le document OpenAPI généré par ASP.NET Core.
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Dragon's Keep API"));
}

app.UseHttpsRedirection();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
// Après l'authentification et l'autorisation : l'utilisateur est connu (compteur par utilisateur),
// et une requête sans jeton reçoit 401 sans consommer de tentative.
app.UseRateLimiter();

app.MapAuthEndpoints();
app.MapAccountEndpoints();
app.MapCampaignEndpoints();
app.MapCampaignInviteEndpoints();
app.MapRulesEndpoints();
app.MapCharacterEndpoints();
app.MapCampaignCharacterEndpoints();

await app.RunAsync();
