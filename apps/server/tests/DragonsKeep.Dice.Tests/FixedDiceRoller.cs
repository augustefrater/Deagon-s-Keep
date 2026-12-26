namespace DragonsKeep.Dice.Tests;

/// <summary>Rend les résultats donnés, dans l'ordre, et vérifie que chaque dé lancé est celui attendu.</summary>
internal sealed class FixedDiceRoller(int expectedSides, params int[] results) : IDiceRoller
{
    private readonly Queue<int> _results = new(results);

    public int Remaining => _results.Count;

    public int Roll(int sides)
    {
        Assert.Equal(expectedSides, sides);
        return _results.Dequeue();
    }
}
