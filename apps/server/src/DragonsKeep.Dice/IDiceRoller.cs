namespace DragonsKeep.Dice;

/// <summary>
/// Lance un dé. L'API utilise <see cref="CryptoDiceRoller"/> ; les tests la remplacent par des résultats fixés.
/// Pas de parseur d'expressions (« 2d6+3 ») : il viendra avec les jets de la table.
/// </summary>
public interface IDiceRoller
{
    /// <summary>Un dé à <paramref name="sides"/> faces : un entier de 1 à sides, chaque face également probable.</summary>
    int Roll(int sides);
}
