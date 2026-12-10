namespace Blackjack.Core.Tests;

public class PayoutCalculatorTests
{
    private readonly PayoutCalculator _calculator = new();

    [Theory]
    [InlineData(1, 2)]
    [InlineData(10, 20)]
    public void PlayerWins_ReturnsDoubleTheBet(int bet, int expected)
    {
        Assert.Equal(expected, _calculator.ChipsReturned(Outcome.PlayerWins, bet));
    }

    [Theory]
    [InlineData(2, 5)]    // 2 staked + 3 won
    [InlineData(10, 25)]  // 10 staked + 15 won
    public void PlayerBlackjack_PaysThreeToTwo(int bet, int expected)
    {
        Assert.Equal(expected, _calculator.ChipsReturned(Outcome.PlayerBlackjack, bet));
    }

    [Theory]
    [InlineData(1, 3)]    // 1 staked + 1.5 won, rounded up to 2
    [InlineData(3, 8)]    // 3 staked + 4.5 won, rounded up to 5
    public void PlayerBlackjack_OddBet_RoundsUp(int bet, int expected)
    {
        Assert.Equal(expected, _calculator.ChipsReturned(Outcome.PlayerBlackjack, bet));
    }

    [Fact]
    public void Push_ReturnsTheBet()
    {
        Assert.Equal(10, _calculator.ChipsReturned(Outcome.Push, 10));
    }

    [Theory]
    [InlineData(Outcome.DealerWins)]
    [InlineData(Outcome.DealerBlackjack)]
    public void PlayerLoses_ReturnsNothing(Outcome outcome)
    {
        Assert.Equal(0, _calculator.ChipsReturned(outcome, 10));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void BetNotPositive_Throws(int bet)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _calculator.ChipsReturned(Outcome.PlayerWins, bet));
    }
}
