using DragonsKeep.Rules.Definitions;

namespace DragonsKeep.Rules.Characters;

/// <summary>
/// La fiche calculée par le moteur, jamais stockée : recalculée à chaque lecture depuis le build et l'état.
/// Elle se complète avec les fonctionnalités suivantes (compétences, PV, CA, incantation…).
/// </summary>
public sealed record CharacterSheet
{
    public required int Level { get; init; }

    public required int ProficiencyBonus { get; init; }

    /// <summary>Clés « str », « dex »… comme dans le build.</summary>
    public required IReadOnlyDictionary<Ability, AbilitySheet> Abilities { get; init; }
}

public sealed record AbilitySheet(int Score, int Modifier, int SavingThrow, bool Proficient);
