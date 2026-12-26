namespace DragonsKeep.Rules.Characters;

/// <summary>
/// Une erreur du build. Path suit le JSON du build (« classes[0].levels[0].choices.skills »), pour que le
/// front la place sur le bon champ. Une erreur <see cref="CharacterErrorCodes.ChoiceMissing"/> porte les
/// options permises : c'est aussi ce qui dit au front quels choix restent à faire.
/// </summary>
public sealed record CharacterError(string Path, string Code, string Message, IReadOnlyList<string>? Options = null);

/// <summary>Codes stables, lus par le front : ne pas les renommer.</summary>
public static class CharacterErrorCodes
{
    /// <summary>Un choix n'est pas fait, ou pas assez d'éléments sont choisis.</summary>
    public const string ChoiceMissing = "choice_missing";

    /// <summary>Un choix est fait, mais sa valeur n'est pas permise (option hors liste, trop de points, mauvaise forme).</summary>
    public const string ChoiceInvalid = "choice_invalid";

    /// <summary>Les valeurs de base ne respectent pas la méthode choisie (tableau standard, achat de points, tirage).</summary>
    public const string InvalidAbilityScores = "invalid_ability_scores";

    /// <summary>Un slug cité n'existe pas dans la version des règles du personnage.</summary>
    public const string UnknownReference = "unknown_reference";

    /// <summary>Le build ou l'état a un format plus récent que celui que le moteur connaît.</summary>
    public const string UnsupportedSchemaVersion = "unsupported_schema_version";

    /// <summary>Plus d'une classe : le multiclassage n'est pas encore pris en charge.</summary>
    public const string MulticlassNotSupported = "multiclass_not_supported";

    /// <summary>Les niveaux d'une classe ne vont pas de 1 à n sans trou, ou dépassent 20.</summary>
    public const string InvalidLevels = "invalid_levels";

    /// <summary>Plus d'une armure, ou plus d'un bouclier, équipés en même temps.</summary>
    public const string InvalidEquipment = "invalid_equipment";
}
