using System.Security.Cryptography;

namespace DragonsKeep.Dice;

/// <summary>
/// Dés tirés par <see cref="RandomNumberGenerator"/> : imprévisibles, même pour qui connaît les tirages
/// précédents (Random est prévisible). GetInt32 est sans biais : chaque face a exactement la même probabilité.
/// </summary>
public sealed class CryptoDiceRoller : IDiceRoller
{
    public int Roll(int sides)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(sides, 2);
        // Borne haute exclue.
        return RandomNumberGenerator.GetInt32(1, sides + 1);
    }
}
