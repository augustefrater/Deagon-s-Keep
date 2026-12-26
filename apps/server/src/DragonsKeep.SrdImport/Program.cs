using DragonsKeep.Infrastructure;
using DragonsKeep.SrdImport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

// Importe le SRD dans le schéma rules, après avoir appliqué les migrations. Rejouable : un contenu déjà importé
// n'est pas réimporté. Code de sortie 0 si la version existe à la fin, 1 sinon (docker compose bloque alors l'API).
//   dotnet run --project src/DragonsKeep.SrdImport            (data/ cherché en remontant depuis le dossier courant)
//   Srd__DataDirectory=/app/data dotnet DragonsKeep.SrdImport.dll   (image Docker)
var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddAppDatabase();
// Les milliers d'INSERT de l'import n'ont rien à faire dans la sortie : seuls les avertissements d'EF restent.
builder.Logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.Warning);
// Sur une base neuve, MigrateAsync lit l'historique des migrations avant de le créer, et EF journalise cet échec
// attendu comme une erreur. Une vraie erreur SQL lève une exception : elle s'affiche et le code de sortie est non nul.
builder.Logging.AddFilter("Microsoft.EntityFrameworkCore.Database.Command", LogLevel.None);

using var host = builder.Build();
var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("SrdImport");

try
{
    var dataDirectory = builder.Configuration["Srd:DataDirectory"];
    var source = dataDirectory is null
        ? SrdImportSource.FindInRepository(Directory.GetCurrentDirectory())
        : SrdImportSource.FromDataDirectory(dataDirectory);

    await using var scope = host.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    // Comme l'API au démarrage : EF Core verrouille la table d'historique, deux migrations simultanées s'attendent.
    await db.Database.MigrateAsync();

    var result = await new SrdImporter(db, TimeProvider.System).ImportAsync(source);
    if (result.Created)
    {
        ImportLog.Imported(logger, result.RulesetVersionId);
    }
    else
    {
        ImportLog.AlreadyImported(logger, result.RulesetVersionId);
    }

    return 0;
}
catch (Exception exception) when (exception is InvalidDataException or DirectoryNotFoundException or FileNotFoundException)
{
    // Donnée ou fichier invalide : le message dit quoi corriger, la pile n'apporte rien.
    ImportLog.Refused(logger, exception.Message);
    return 1;
}

/// <summary>Messages de l'importeur, générés à la compilation (règle CA1848 du dépôt).</summary>
internal static partial class ImportLog
{
    [LoggerMessage(Level = LogLevel.Information, Message = "SRD importé : version {Version}.")]
    public static partial void Imported(ILogger logger, Guid version);

    [LoggerMessage(Level = LogLevel.Information, Message = "SRD déjà importé : version {Version}, rien à faire.")]
    public static partial void AlreadyImported(ILogger logger, Guid version);

    [LoggerMessage(Level = LogLevel.Error, Message = "Import du SRD refusé : {Reason}")]
    public static partial void Refused(ILogger logger, string reason);
}
