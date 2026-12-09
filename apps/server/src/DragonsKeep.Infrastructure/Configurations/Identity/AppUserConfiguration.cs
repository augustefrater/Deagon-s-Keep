using DragonsKeep.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DragonsKeep.Infrastructure.Configurations.Identity;

internal sealed class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
{
    public void Configure(EntityTypeBuilder<AppUser> builder)
    {
        builder.ToTable("users", Schemas.Identity);

        builder.Property(u => u.DisplayName)
            .HasMaxLength(AppUser.DisplayNameMaxLength);

        // Identity déclare ces index avec des noms PascalCase codés en dur : on les aligne sur le snake_case.
        builder.HasIndex(u => u.NormalizedUserName)
            .HasDatabaseName("ix_users_normalized_user_name");

        // Identity vérifie l'unicité de l'email dans le code (RequireUniqueEmail) ;
        // l'index unique la garantit aussi en base, même en cas d'inscriptions simultanées.
        builder.HasIndex(u => u.NormalizedEmail)
            .HasDatabaseName("ix_users_normalized_email")
            .IsUnique();
    }
}
