namespace DragonsKeep.Rules.Definitions;

/// <summary>
/// Historique (table rules.backgrounds). En 5.2, il donne les bonus de caractéristiques (un choix de type
/// <see cref="ChoiceKind.AbilityScoreIncrease"/> sur ses trois caractéristiques), deux compétences,
/// un outil et un don d'origine.
/// </summary>
public sealed record BackgroundDefinition : RulesDefinition
{
    public required string Description { get; init; }

    /// <summary>Maîtrises données sans choix (compétences, outil).</summary>
    public IReadOnlyList<ProficiencyEffect> Proficiencies { get; init; } = [];

    /// <summary>Don d'origine donné par l'historique, avec les choix que l'historique fixe lui-même.</summary>
    public required FeatGrant OriginFeat { get; init; }

    /// <summary>Choix de l'historique : ses bonus de caractéristiques, et l'outil quand il est au choix (le soldat choisit un jeu).</summary>
    public required IReadOnlyList<ChoiceDefinition> Choices { get; init; }
}

/// <summary>
/// Un don accordé par les données, dont certains choix sont déjà faits :
/// l'acolyte reçoit Initié à la magie avec la liste du clerc ({ "spellList": ["cleric"] }).
/// Les autres choix du don restent au joueur.
/// </summary>
public sealed record FeatGrant
{
    public required string Feat { get; init; }

    public IReadOnlyDictionary<string, IReadOnlyList<string>> FixedChoices { get; init; } =
        new Dictionary<string, IReadOnlyList<string>>();
}
