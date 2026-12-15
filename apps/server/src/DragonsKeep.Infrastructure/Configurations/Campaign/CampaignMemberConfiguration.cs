using DragonsKeep.Infrastructure.Campaigns;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DragonsKeep.Infrastructure.Configurations.Campaign;

internal sealed class CampaignMemberConfiguration : IEntityTypeConfiguration<CampaignMember>
{
    public void Configure(EntityTypeBuilder<CampaignMember> builder)
    {
        builder.ToTable("campaign_members", Schemas.Campaign, table =>
            table.HasCheckConstraint("ck_campaign_members_role", "role IN ('gm', 'player')"));

        // Un utilisateur apparaît au plus une fois dans une campagne.
        builder.HasKey(m => new { m.CampaignId, m.UserId });

        // Texte minuscule lisible en base (« gm », « player »), comme dans l'API.
        builder.Property(m => m.Role)
            .HasConversion(
                role => role.ToString().ToLowerInvariant(),
                value => Enum.Parse<CampaignRole>(value, true));

        // Exactement un MJ par campagne, garanti par la base même en cas de bug applicatif.
        builder.HasIndex(m => m.CampaignId)
            .HasDatabaseName("ix_campaign_members_single_gm")
            .IsUnique()
            .HasFilter("role = 'gm'");

        // Supprimer un compte retire ses adhésions. Les campagnes dont il est MJ sont supprimées
        // explicitement avec le compte (étape suppression), pour ne pas laisser de campagne sans MJ.
        builder.HasOne(m => m.User)
            .WithMany()
            .HasForeignKey(m => m.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
