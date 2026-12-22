using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DragonsKeep.Infrastructure.Configurations.Campaign;

// « Campaigns.Campaign » : dans ce namespace (…Configurations.Campaign), « Campaign » seul désigne le namespace.
internal sealed class CampaignConfiguration : IEntityTypeConfiguration<Campaigns.Campaign>
{
    public void Configure(EntityTypeBuilder<Campaigns.Campaign> builder)
    {
        builder.ToTable("campaigns", Schemas.Campaign);

        builder.Property(c => c.Name)
            .HasMaxLength(Campaigns.Campaign.NameMaxLength);

        // Supprimer une campagne supprime ses membres : la base s'en charge, pas le code.
        builder.HasMany(c => c.Members)
            .WithOne()
            .HasForeignKey(m => m.CampaignId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
