using DragonsKeep.Rules.Definitions;

namespace DragonsKeep.Infrastructure.Rules;

/// <summary>
/// Ligne d'une table de contenu rules.* : une définition d'une version des règles.
/// Slug et Name sont copiés de <see cref="Data"/> en colonnes pour l'index unique et le tri ;
/// le reste de la définition est dans la colonne jsonb data.
/// Tout est en init : le contenu d'une version ne change jamais après l'import.
/// </summary>
public abstract class RulesEntry<TDefinition>
    where TDefinition : RulesDefinition
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public Guid RulesetVersionId { get; init; }

    public required string Slug { get; init; }

    public required string Name { get; init; }

    public required TDefinition Data { get; init; }
}

// Tables sans colonne de filtre en plus : leur liste complète est renvoyée telle quelle.

public sealed class SpeciesEntry : RulesEntry<SpeciesDefinition>;

public sealed class ClassEntry : RulesEntry<ClassDefinition>;

public sealed class BackgroundEntry : RulesEntry<BackgroundDefinition>;

public sealed class SkillEntry : RulesEntry<SkillDefinition>;

public sealed class LanguageEntry : RulesEntry<LanguageDefinition>;

public sealed class ConditionEntry : RulesEntry<ConditionDefinition>;
