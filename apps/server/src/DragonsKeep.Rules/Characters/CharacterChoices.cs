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

    // Les maîtrises acquises, quelle qu'en soit la source (données sans choix, effets, choix). Le resolver s'en
    // sert pour refuser une maîtrise déjà acquise ; la fiche les affiche.

    public HashSet<string> Skills { get; } = new(StringComparer.Ordinal);

    /// <summary>Compétences avec Expertise : le bonus de maîtrise compte double.</summary>
    public HashSet<string> Expertise { get; } = new(StringComparer.Ordinal);

    public HashSet<string> Tools { get; } = new(StringComparer.Ordinal);

    /// <summary>Le Commun est connu de tout personnage (règle de création du SRD 5.2.1).</summary>
    public HashSet<string> Languages { get; } = new(StringComparer.Ordinal) { "common" };

    /// <summary>« light », « medium », « heavy », « shield ».</summary>
    public HashSet<string> Armor { get; } = new(StringComparer.Ordinal);

    /// <summary>« simple », « martial », ou une arme précise (« rapier »).</summary>
    public HashSet<string> Weapons { get; } = new(StringComparer.Ordinal);

    public HashSet<string> WeaponMasteries { get; } = new(StringComparer.Ordinal);
}

internal sealed record ResolvedChoice(string Path, string Source, ChoiceDefinition Definition, IReadOnlyList<string> Slugs);

/// <summary>Un don pris, avec ses choix (fixés par l'historique compris), par clé.</summary>
internal sealed record TakenFeat(string Path, string Source, int Level, FeatDefinition Feat, IReadOnlyDictionary<string, IReadOnlyList<string>> Choices);

internal sealed record AbilityIncrease(IReadOnlyDictionary<Ability, int> Points, int Maximum);

internal sealed record GrantedFeature(FeatureDefinition Feature, string Source);
