using DragonsKeep.Rules.Definitions;

namespace DragonsKeep.Rules.Characters;

/// <summary>
/// Les définitions d'une version des règles, par slug, chargées par l'API : le moteur ne lit jamais la base.
/// Le contenu complet (et non celui que le build cite) : les options d'un choix manquant en ont besoin
/// (« choisissez 2 sorts mineurs parmi… »). Une version ne change jamais : l'API peut la garder en cache.
/// </summary>
public sealed record Ruleset
{
    public required IReadOnlyDictionary<string, SpeciesDefinition> Species { get; init; }

    public required IReadOnlyDictionary<string, BackgroundDefinition> Backgrounds { get; init; }

    public required IReadOnlyDictionary<string, ClassDefinition> Classes { get; init; }

    public required IReadOnlyDictionary<string, FeatDefinition> Feats { get; init; }

    public required IReadOnlyDictionary<string, SpellDefinition> Spells { get; init; }

    public required IReadOnlyDictionary<string, ItemDefinition> Items { get; init; }

    public required IReadOnlyDictionary<string, SkillDefinition> Skills { get; init; }

    public required IReadOnlyDictionary<string, LanguageDefinition> Languages { get; init; }

    /// <summary>Raccourci pour construire un dictionnaire par slug depuis une liste de définitions.</summary>
    public static IReadOnlyDictionary<string, TDefinition> BySlug<TDefinition>(IEnumerable<TDefinition> definitions)
        where TDefinition : RulesDefinition =>
        definitions.ToDictionary(d => d.Slug, StringComparer.Ordinal);
}
