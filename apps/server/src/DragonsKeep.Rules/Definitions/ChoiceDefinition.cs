namespace DragonsKeep.Rules.Definitions;

/// <summary>
/// Un choix que les données imposent au joueur (« choisissez 2 compétences parmi… »).
/// Le moteur valide tous les choix avec ce seul modèle, sans connaître chaque classe ni chaque don.
/// </summary>
public sealed record ChoiceDefinition
{
    /// <summary>Clé du choix dans le build (« skills », « cantrips », « subclass »…).</summary>
    public required string Key { get; init; }

    public required ChoiceKind Kind { get; init; }

    /// <summary>
    /// Nombre d'éléments à choisir. Pour <see cref="ChoiceKind.AbilityScoreIncrease"/>, nombre de points
    /// à répartir, au plus 2 par caractéristique : 3 points = +2/+1 ou +1/+1/+1 (historique),
    /// 2 points = +2 ou +1/+1 (don d'amélioration de caractéristiques).
    /// </summary>
    public required int Count { get; init; }

    /// <summary>
    /// Slugs permis. Vide : tout élément du type est permis (pour les sorts, ceux de la liste de sorts
    /// de la source du choix : la classe, ou la liste choisie pour le don Initié à la magie).
    /// </summary>
    public IReadOnlyList<string> Options { get; init; } = [];

    /// <summary>Niveau maximal d'un sort choisi (0 = sorts mineurs). Absent : limité par les emplacements.</summary>
    public int? MaxSpellLevel { get; init; }

    /// <summary>Score maximal après une augmentation de caractéristique : 20, ou 30 pour un don épique.</summary>
    public int? ScoreMaximum { get; init; }

    /// <summary>
    /// Pour <see cref="ChoiceKind.Option"/> : les options elles-mêmes, chacune avec ses effets et ses sorts
    /// (Ordre divin du clerc : Protecteur ou Thaumaturge). Les slugs de ces capacités sont les options permises.
    /// </summary>
    public IReadOnlyList<FeatureDefinition> Features { get; init; } = [];
}

public enum ChoiceKind
{
    Skill,
    /// <summary>Compétences ou outils, mélangés (don Doué : trois au choix).</summary>
    SkillOrTool,
    Expertise,
    Tool,
    Language,
    Cantrip,
    Spell,
    SpellList,
    SpellcastingAbility,
    Feat,
    Subclass,
    Lineage,
    Size,
    WeaponMastery,
    AbilityScoreIncrease,
    Option,
}
