using DragonsKeep.Infrastructure.Campaigns;
using DragonsKeep.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DragonsKeep.Infrastructure;

/// <summary>
/// Unique DbContext de l'application : une seule base, plusieurs schémas PostgreSQL,
/// un seul historique de migrations.
/// </summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<Campaign> Campaigns => Set<Campaign>();

    public DbSet<CampaignMember> CampaignMembers => Set<CampaignMember>();

    public DbSet<CampaignInvite> CampaignInvites => Set<CampaignInvite>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Identity déclare d'abord ses entités (avec ses noms par défaut, AspNetUsers...)...
        base.OnModelCreating(builder);

        // ...puis nos classes IEntityTypeConfiguration (dossier Configurations/) les renomment
        // et configurent nos propres entités.
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
