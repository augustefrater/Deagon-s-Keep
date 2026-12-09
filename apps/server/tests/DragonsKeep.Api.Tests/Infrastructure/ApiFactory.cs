using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

namespace DragonsKeep.Api.Tests.Infrastructure;

/// <summary>
/// Démarre l'API en mémoire sur un vrai PostgreSQL éphémère (conteneur Docker).
/// Une seule instance pour toute la collection « Api » : le conteneur démarre une fois et les
/// migrations s'appliquent une fois. Les tests restent indépendants parce que chacun crée
/// ses propres comptes, avec des emails uniques : aucun nettoyage n'est nécessaire entre eux.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    // Même image que docker-compose.yml.
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18").Build();

    public Task InitializeAsync() => _postgres.StartAsync();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", _postgres.GetConnectionString());
        builder.UseSetting("Database:MigrateOnStartup", "true");
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }
}

[CollectionDefinition(Name)]
public sealed class ApiCollectionDefinition : ICollectionFixture<ApiFactory>
{
    public const string Name = "Api";
}
