using System.Text.Json;
using System.Text.Json.Serialization;
using DragonsKeep.Rules.Definitions;

namespace DragonsKeep.Rules.Characters;

/// <summary>
/// Les choix du joueur (colonne build de campaign.characters). Tout est facultatif : un brouillon s'enregistre
/// incomplet, et ce qui manque revient en erreurs <see cref="CharacterErrorCodes.ChoiceMissing"/> avec ses options.
/// Ce que les données donnent sans choix (maîtrises de l'historique, don d'origine…) n'y est jamais recopié.
/// Un champ inconnu est refusé (400 dans l'API) par l'attribut de chaque record du build, et non par les options
/// JSON : l'API lit le corps des requêtes avec ses propres options, moins strictes que <see cref="RulesJson"/>.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CharacterBuild
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;

    public string? Species { get; init; }

    /// <summary>Choix déclarés par l'espèce : lignée, taille, compétence de Sens aiguisés…</summary>
    public IReadOnlyDictionary<string, JsonElement> SpeciesChoices { get; init; } = new Dictionary<string, JsonElement>();

    public string? Background { get; init; }

    /// <summary>Choix de l'historique (bonus de caractéristiques), et le don d'origine sous la clé originFeat.</summary>
    public IReadOnlyDictionary<string, JsonElement> BackgroundChoices { get; init; } = new Dictionary<string, JsonElement>();

    /// <summary>Langues choisies, en plus du Commun que tout personnage parle.</summary>
    public IReadOnlyList<string> Languages { get; init; } = [];

    public AbilityScoresBuild? AbilityScores { get; init; }

    /// <summary>Une seule classe pour l'instant : la liste prépare le multiclassage.</summary>
    public IReadOnlyList<ClassBuild> Classes { get; init; } = [];
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record AbilityScoresBuild
{
    public required AbilityScoreMethod Method { get; init; }

    /// <summary>Les valeurs réparties par le joueur, avant les bonus d'historique et de dons.</summary>
    public IReadOnlyDictionary<Ability, int> Base { get; init; } = new Dictionary<Ability, int>();

    /// <summary>Les 6 valeurs tirées par le serveur (méthode roll). Jamais acceptées du client.</summary>
    public IReadOnlyList<int>? Rolled { get; init; }
}

public enum AbilityScoreMethod
{
    [JsonStringEnumMemberName("standard-array")] StandardArray,
    [JsonStringEnumMemberName("point-buy")] PointBuy,
    Roll,
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ClassBuild
{
    public required string Class { get; init; }

    /// <summary>La liste actuelle des sorts préparés de la classe (hors sorts accordés).</summary>
    public IReadOnlyList<string> PreparedSpells { get; init; } = [];

    /// <summary>Grimoire du magicien ; null pour les autres classes.</summary>
    public IReadOnlyList<string>? Spellbook { get; init; }

    /// <summary>Un élément par niveau pris dans la classe, dans l'ordre : 1, 2, 3…</summary>
    public IReadOnlyList<ClassLevelBuild> Levels { get; init; } = [];
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ClassLevelBuild
{
    public required int Level { get; init; }

    public required HitPointsBuild HitPoints { get; init; }

    /// <summary>Choix déclarés par ce niveau de la classe (ou de la sous-classe) : compétences, sorts mineurs, sous-classe, don…</summary>
    public IReadOnlyDictionary<string, JsonElement> Choices { get; init; } = new Dictionary<string, JsonElement>();
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record HitPointsBuild
{
    public required HitPointsMethod Method { get; init; }

    /// <summary>Le résultat du dé (jamais le modificateur de Constitution) : tiré par le serveur pour roll.</summary>
    public int? Value { get; init; }
}

public enum HitPointsMethod
{
    /// <summary>Le dé au maximum : obligatoire au niveau 1.</summary>
    Max,

    /// <summary>Moitié du dé + 1.</summary>
    Average,

    /// <summary>Tiré par le serveur.</summary>
    Roll,
}
