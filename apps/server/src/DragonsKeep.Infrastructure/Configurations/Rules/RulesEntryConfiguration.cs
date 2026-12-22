using System.Text.Json;
using DragonsKeep.Infrastructure.Rules;
using DragonsKeep.Rules;
using DragonsKeep.Rules.Definitions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DragonsKeep.Infrastructure.Configurations.Rules;

/// <summary>
/// Configuration commune aux tables de contenu rules.* : même forme, seul le nom de table change.
/// Abstraite, elle n'est pas appliquée seule par ApplyConfigurationsFromAssembly : ce sont ses sous-classes,
/// une par table, qui le sont.
/// </summary>
internal abstract class RulesEntryConfiguration<TEntry, TDefinition>(string tableName) : IEntityTypeConfiguration<TEntry>
    where TEntry : RulesEntry<TDefinition>
    where TDefinition : RulesDefinition
{
    public virtual void Configure(EntityTypeBuilder<TEntry> builder)
    {
        builder.ToTable(tableName, Schemas.Rules);

        // Un slug par version. L'index commence par ruleset_version_id : il sert aussi la clé étrangère,
        // EF n'en crée donc pas un second.
        builder.HasIndex(e => new { e.RulesetVersionId, e.Slug })
            .IsUnique();

        // Supprimer une version supprime son contenu. Une version liée à des personnages ne peut pas être
        // supprimée (RESTRICT côté campaign.characters, étape 4C).
        builder.HasOne<RulesetVersion>()
            .WithMany()
            .HasForeignKey(e => e.RulesetVersionId)
            .OnDelete(DeleteBehavior.Cascade);

        // La définition est stockée en jsonb avec les options de DragonsKeep.Rules, celles du moteur et de
        // l'importeur. Pas de ToJson() d'EF : il ne gère pas le polymorphisme des effets.
        // Les définitions sont immuables (records en init) : le comparateur par défaut d'EF suffit.
        // IsRequired explicite : EF ne lit pas la nullabilité d'une propriété de type générique (TDefinition)
        // et rendrait sinon la colonne nullable.
        builder.Property(e => e.Data)
            .IsRequired()
            .HasColumnType("jsonb")
            .HasConversion(
                definition => JsonSerializer.Serialize(definition, RulesJson.Options),
                json => JsonSerializer.Deserialize<TDefinition>(json, RulesJson.Options)!);
    }
}

internal sealed class SpeciesEntryConfiguration() : RulesEntryConfiguration<SpeciesEntry, SpeciesDefinition>("species");

internal sealed class ClassEntryConfiguration() : RulesEntryConfiguration<ClassEntry, ClassDefinition>("classes");

internal sealed class BackgroundEntryConfiguration() : RulesEntryConfiguration<BackgroundEntry, BackgroundDefinition>("backgrounds");

internal sealed class SkillEntryConfiguration() : RulesEntryConfiguration<SkillEntry, SkillDefinition>("skills");

internal sealed class LanguageEntryConfiguration() : RulesEntryConfiguration<LanguageEntry, LanguageDefinition>("languages");

internal sealed class ConditionEntryConfiguration() : RulesEntryConfiguration<ConditionEntry, ConditionDefinition>("conditions");
