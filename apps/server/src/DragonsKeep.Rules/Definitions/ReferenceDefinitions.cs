namespace DragonsKeep.Rules.Definitions;

/// <summary>Compétence (table rules.skills) et la caractéristique dont elle dépend.</summary>
public sealed record SkillDefinition : RulesDefinition
{
    public required Ability Ability { get; init; }

    public required string Description { get; init; }
}

/// <summary>Langue (table rules.languages). Le personnage choisit deux langues standard à la création.</summary>
public sealed record LanguageDefinition : RulesDefinition
{
    /// <summary>Langue standard (table « Standard Languages »), sinon rare.</summary>
    public required bool Standard { get; init; }
}

/// <summary>État (table rules.conditions) : « poisoned », « unconscious »…</summary>
public sealed record ConditionDefinition : RulesDefinition
{
    public required string Description { get; init; }
}
