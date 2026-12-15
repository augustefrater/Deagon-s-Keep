using DragonsKeep.Infrastructure.Campaigns;
using DragonsKeep.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DragonsKeep.Infrastructure.Configurations.Campaign;

internal sealed class CampaignInviteConfiguration : IEntityTypeConfiguration<CampaignInvite>
{
    public void Configure(EntityTypeBuilder<CampaignInvite> builder)
    {
        builder.ToTable("campaign_invites", Schemas.Campaign);

        builder.Property(i => i.Code)
            .HasMaxLength(CampaignInvite.CodeLength);

        // Un code désigne une seule invitation : c'est par lui que « rejoindre » la retrouve.
        // L'index protège aussi contre une collision de codes, extrêmement improbable.
        builder.HasIndex(i => i.Code)
            .IsUnique();

        // Supprimer une campagne supprime ses invitations : la base s'en charge (point d'extension 3).
        builder.HasOne<Campaigns.Campaign>()
            .WithMany()
            .HasForeignKey(i => i.CampaignId)
            .OnDelete(DeleteBehavior.Cascade);

        // Seul le MJ crée des invitations, et ses campagnes partent avec son compte :
        // la cascade ne fait que compléter ce cas, sans jamais bloquer une suppression de compte.
        // Nom explicite : sans navigation, EF le dériverait du nom de table par défaut d'Identity (asp_net_users).
        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(i => i.CreatedBy)
            .HasConstraintName("fk_campaign_invites_users_created_by")
            .OnDelete(DeleteBehavior.Cascade);
    }
}
