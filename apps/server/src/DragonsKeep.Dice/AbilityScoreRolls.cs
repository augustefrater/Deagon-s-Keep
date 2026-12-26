namespace DragonsKeep.Dice;

public static class AbilityScoreRolls
{
    public const int Count = 6;

    /// <summary>
    /// Les 6 valeurs de la méthode « roll » du SRD 5.2.1 : pour chacune, 4d6 dont on garde les 3 meilleurs.
    /// Le joueur les répartit ensuite entre ses caractéristiques.
    /// </summary>
    public static IReadOnlyList<int> RollAbilityScores(this IDiceRoller roller) =>
        [.. Enumerable.Range(0, Count).Select(_ => roller.RollFourKeepThree())];

    private static int RollFourKeepThree(this IDiceRoller roller)
    {
        int[] dice = [roller.Roll(6), roller.Roll(6), roller.Roll(6), roller.Roll(6)];
        return dice.Sum() - dice.Min();
    }
}
