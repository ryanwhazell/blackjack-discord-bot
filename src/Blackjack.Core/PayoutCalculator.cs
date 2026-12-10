namespace Blackjack.Core;

/// <summary>
/// Works out how many chips a player gets back when a round ends.
/// </summary>
/// <remarks>
/// The bet is taken from the player's balance when it is placed, so the amount returned
/// includes the original stake: a win on a 10-chip bet returns 20 (the 10 staked plus 10 won),
/// and a loss returns nothing.
/// </remarks>
public sealed class PayoutCalculator
{
    /// <param name="outcome">How the round ended.</param>
    /// <param name="bet">The final bet, including any double down.</param>
    /// <returns>The chips to add back to the player's balance.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="bet"/> is zero or negative.</exception>
    public int ChipsReturned(Outcome outcome, int bet)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bet);

        return outcome switch
        {
            Outcome.PlayerBlackjack => bet + BlackjackWinnings(bet),
            Outcome.PlayerWins => bet * 2,
            Outcome.Push => bet,
            _ => 0
        };
    }

    // Blackjack pays 3:2. Chips are whole numbers, so odd bets round up in the player's favour:
    // a 1-chip bet wins 2 rather than 1, keeping a blackjack worth more than a normal win.
    // (bet * 3 + 1) / 2 is "bet * 1.5, rounded up" using whole-number division only.
    private static int BlackjackWinnings(int bet) => ((bet * 3) + 1) / 2;
}
