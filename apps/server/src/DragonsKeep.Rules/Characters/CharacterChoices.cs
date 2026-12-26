using DragonsKeep.Rules.Definitions;

namespace DragonsKeep.Rules.Characters;

/// <summary>
/// Ce que les choix du build donnent, une fois validés : la matière de la fiche. Les fonctionnalités suivantes
/// y lisent les compétences et sorts choisis, les dons pris et les capacités accordées.
/// </summary>
internal sealed class CharacterChoices
{
    /// <summary>Chaque choix fait, avec ses slugs (vide pour une augmentation de caractéristiques ou un don).</summary>
    public List<ResolvedChoice> Choices { get; } = [];

    public List<TakenFeat> Feats { get; } = [];

    /// <summary>Dans l'ordre où elles s'appliquent : historique, puis dons par niveau.</summary>
    public List<AbilityIncrease> Increases { get; } = [];

    /// <summary>Traits, aptitudes, options et bénéfices de dons, avec ce qui les donne (slug de l'espèce, de la classe…).</summary>
    public List<GrantedFeature> Features { get; } = [];
}

internal sealed record ResolvedChoice(string Path, string Source, ChoiceDefinition Definition, IReadOnlyList<string> Slugs);

/// <summary>Un don pris, avec ses choix (fixés par l'historique compris), par clé.</summary>
internal sealed record TakenFeat(string Path, string Source, int Level, FeatDefinition Feat, IReadOnlyDictionary<string, IReadOnlyList<string>> Choices);

internal sealed record AbilityIncrease(IReadOnlyDictionary<Ability, int> Points, int Maximum);

internal sealed record GrantedFeature(FeatureDefinition Feature, string Source);
