using System.Text.Json;
using DragonsKeep.Infrastructure.Rules;
using DragonsKeep.Rules.Definitions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DragonsKeep.Infrastructure.Configurations.Rules;

internal sealed class FeatEntryConfiguration() : RulesEntryConfiguration<FeatEntry, FeatDefinition>("feats")
{
    public override void Configure(EntityTypeBuilder<FeatEntry> builder)
    {
        base.Configure(builder);

        builder.ToTable(table =>
            table.HasCheckConstraint(
                "ck_feats_category",
                "category IN ('origin', 'general', 'fightingStyle', 'epicBoon')"));

        // Même orthographe qu'en JSON et dans l'API (« fightingStyle ») : une seule valeur à connaître.
        builder.Property(f => f.Category)
            .HasConversion(
                category => JsonNamingPolicy.CamelCase.ConvertName(category.ToString()),
                value => Enum.Parse<FeatCategory>(value, true));
    }
}
