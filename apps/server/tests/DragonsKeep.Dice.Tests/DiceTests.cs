namespace DragonsKeep.Dice.Tests;

public sealed class DiceTests
{
    [Theory]
    [InlineData(4)]
    [InlineData(6)]
    [InlineData(20)]
    public void CryptoRoll_GivesEveryFaceAndNothingElse(int sides)
    {
        var roller = new CryptoDiceRoller();

        // 200 lancers par face : la probabilité qu'une face ne sorte jamais est négligeable (moins de 10⁻¹⁰ pour un d20).
        var faces = Enumerable.Range(0, 200 * sides).Select(_ => roller.Roll(sides)).ToHashSet();

        Assert.Equal(Enumerable.Range(1, sides).ToHashSet(), faces);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(0)]
    [InlineData(-6)]
    public void CryptoRoll_WithFewerThanTwoSides_Throws(int sides)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CryptoDiceRoller().Roll(sides));
    }

    [Fact]
    public void RollAbilityScores_KeepsThreeHighestOfFourD6()
    {
        // Six fois 4d6 : le plus petit dé de chaque groupe est écarté, même s'il est en double.
        var roller = new FixedDiceRoller(6,
            6, 6, 6, 6,   // 18
            1, 2, 3, 4,   // 9
            4, 1, 5, 1,   // 10 : un seul des deux 1 est écarté
            3, 3, 3, 3,   // 9
            2, 6, 1, 5,   // 13
            1, 1, 1, 1);  // 3

        var scores = roller.RollAbilityScores();

        Assert.Equal([18, 9, 10, 9, 13, 3], scores);
        Assert.Equal(0, roller.Remaining);
    }
}
