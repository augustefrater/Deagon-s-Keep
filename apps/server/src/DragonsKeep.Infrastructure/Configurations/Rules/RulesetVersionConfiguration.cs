using DragonsKeep.Infrastructure.Rules;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DragonsKeep.Infrastructure.Configurations.Rules;

internal sealed class RulesetVersionConfiguration : IEntityTypeConfiguration<RulesetVersion>
{
    public void Configure(EntityTypeBuilder<RulesetVersion> builder)
    {
        builder.ToTable("ruleset_versions", Schemas.Rules);

        // Un même contenu n'est importé qu'une fois, même si deux imports tournent en même temps.
        builder.HasIndex(v => v.Checksum)
            .IsUnique();
    }
}
