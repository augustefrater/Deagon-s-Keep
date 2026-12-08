using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DragonsKeep.Infrastructure;

public static class DatabaseServiceCollectionExtensions
{
    public const string ConnectionStringName = "Default";

    /// <summary>
    /// Enregistre <see cref="AppDbContext"/> sur PostgreSQL, avec les conventions du projet :
    /// noms snake_case et horodatage automatique.
    /// </summary>
    public static IServiceCollection AddAppDatabase(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<TimestampsInterceptor>();

        // Ce callback ne s'exécute qu'à la création d'un DbContext, pas au démarrage :
        // la génération du document OpenAPI au build n'a donc pas besoin de base de données.
        services.AddDbContext<AppDbContext>((serviceProvider, options) =>
        {
            // Jamais écrite en dur : variable d'environnement ConnectionStrings__Default
            // (Docker, CI) ou user-secrets en développement local. Voir .env.example.
            var connectionString = serviceProvider.GetRequiredService<IConfiguration>()
                .GetConnectionString(ConnectionStringName)
                ?? throw new InvalidOperationException(
                    $"La chaîne de connexion 'ConnectionStrings:{ConnectionStringName}' est absente. Voir .env.example.");

            options
                .UseNpgsql(connectionString)
                .UseSnakeCaseNamingConvention()
                .AddInterceptors(serviceProvider.GetRequiredService<TimestampsInterceptor>());
        });

        return services;
    }
}
