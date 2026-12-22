using DragonsKeep.Infrastructure.Rules;
using DragonsKeep.Rules.Definitions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DragonsKeep.Infrastructure.Configurations.Rules;

internal sealed class SpellEntryConfiguration() : RulesEntryConfiguration<SpellEntry, SpellDefinition>("spells")
{
    public override void Configure(EntityTypeBuilder<SpellEntry> builder)
    {
        base.Configure(builder);

        builder.ToTable(table =>
            table.HasCheckConstraint("ck_spells_level", "level BETWEEN 0 AND 9"));

        // Pas d'index GIN sur class_slugs : environ 300 sorts par version, un parcours suffit.
    }
}
