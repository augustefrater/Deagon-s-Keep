using System.Text.Json;
using DragonsKeep.Infrastructure.Identity;
using DragonsKeep.Infrastructure.Rules;
using DragonsKeep.Rules;
using DragonsKeep.Rules.Characters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DragonsKeep.Infrastructure.Configurations.Character;

// « Characters.Character » : dans ce namespace (…Configurations.Character), « Character » seul désigne le namespace.
internal sealed class CharacterConfiguration : IEntityTypeConfiguration<Characters.Character>
{
    public void Configure(EntityTypeBuilder<Characters.Character> builder)
    {
        // La base refuse un état impossible, même en cas de bug du moteur (ADR-0002 : PV ≥ 0, niveau de 1 à 20).
        builder.ToTable("characters", Schemas.Campaign, table =>
        {
            table.HasCheckConstraint("ck_characters_status", "status IN ('draft', 'ready')");
            table.HasCheckConstraint("ck_characters_level", "level BETWEEN 1 AND 20");
            table.HasCheckConstraint("ck_characters_ready_has_state", "status = 'draft' OR state IS NOT NULL");
            table.HasCheckConstraint(
                "ck_characters_hit_points",
                "state IS NULL OR ((state->'hp'->>'current')::int >= 0 AND (state->'hp'->>'temporary')::int >= 0)");
        });

        builder.Property(c => c.Name)
            .HasMaxLength(Characters.Character.NameMaxLength);

        // Texte minuscule lisible en base (« draft », « ready »), comme dans l'API.
        builder.Property(c => c.Status)
            .HasConversion(
                status => status.ToString().ToLowerInvariant(),
                value => Enum.Parse<Characters.CharacterStatus>(value, true));

        builder.Property(c => c.Level)
            .HasConversion<short>();

        // Les documents sont écrits avec les options de DragonsKeep.Rules, comme les définitions de rules.* :
        // le moteur relit exactement ce que l'API a reçu. Pas de ToJson() d'EF, qui ne lit pas les JsonElement
        // des choix. Un état null reste NULL en base : EF n'appelle pas le convertisseur pour null.
        builder.Property(c => c.Build)
            .HasColumnType("jsonb")
            .HasConversion(
                build => JsonSerializer.Serialize(build, RulesJson.Options),
                json => JsonSerializer.Deserialize<CharacterBuild>(json, RulesJson.Options)!);

        builder.Property(c => c.State)
            .HasColumnType("jsonb")
            .HasConversion(
                state => JsonSerializer.Serialize(state, RulesJson.Options),
                json => JsonSerializer.Deserialize<CharacterState>(json, RulesJson.Options));

        builder.Property(c => c.Notes)
            .HasDefaultValue("");

        // uint + IsRowVersion : Npgsql le lie à la colonne système xmin, sans colonne à créer. Une écriture
        // dont la version lue n'est plus celle de la ligne lève DbUpdateConcurrencyException.
        builder.Property(c => c.Version)
            .IsRowVersion();

        // Supprimer un compte supprime ses personnages. Nom explicite, comme pour les invitations : sans
        // navigation, la convention prendrait le nom de table d'Identity d'avant renommage (asp_net_users).
        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(c => c.OwnerId)
            .HasConstraintName("fk_characters_users_owner_id")
            .OnDelete(DeleteBehavior.Cascade);

        // Supprimer une campagne détache ses personnages : le joueur les garde.
        builder.HasOne<Campaigns.Campaign>()
            .WithMany()
            .HasForeignKey(c => c.CampaignId)
            .OnDelete(DeleteBehavior.SetNull);

        // Une version des règles utilisée par un personnage ne peut pas être supprimée.
        builder.HasOne<RulesetVersion>()
            .WithMany()
            .HasForeignKey(c => c.RulesetVersionId)
            .OnDelete(DeleteBehavior.Restrict);

        // Un personnage par joueur et par campagne. L'index commence par campaign_id : il sert aussi la clé
        // étrangère et « les personnages de la campagne » (campaign_id = x implique campaign_id IS NOT NULL,
        // PostgreSQL utilise donc cet index partiel), EF n'en crée pas un second.
        builder.HasIndex(c => new { c.CampaignId, c.OwnerId })
            .HasDatabaseName("ix_characters_one_per_player_and_campaign")
            .IsUnique()
            .HasFilter("campaign_id IS NOT NULL");
    }
}
