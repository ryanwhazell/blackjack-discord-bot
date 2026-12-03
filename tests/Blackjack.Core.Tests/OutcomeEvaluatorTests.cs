namespace Blackjack.Core.Tests;

public class OutcomeEvaluatorTests
{
    private readonly OutcomeEvaluator _evaluator = new();

    // Suit never affects scoring, so this hides it and keeps tests readable.
    private static Hand HandOf(params Rank[] ranks)
    {
        var hand = new Hand();
        foreach (var rank in ranks)
        {
            hand.Add(new Card(rank, Suit.Spades));
        }

        return hand;
    }

    [Fact]
    public void PlayerBusts_DealerWins()
    {
        var player = HandOf(Rank.Five, Rank.Nine, Rank.King);
        var dealer = HandOf(Rank.Ten, Rank.Seven);

        var result = _evaluator.Evaluate(player, dealer);

        Assert.Equal(Outcome.DealerWins, result);
    }

    [Fact]
    public void BothBust()
    {
        var player = HandOf(Rank.Five, Rank.Nine, Rank.King);
        var dealer = HandOf(Rank.Ten, Rank.Seven, Rank.Queen);

        var result = _evaluator.Evaluate(player, dealer);

        Assert.Equal(Outcome.DealerWins, result);
    }

    [Fact]
    public void DealerBusts_PlayerLoses()
    {
        var player = HandOf(Rank.Ten, Rank.Seven);
        var dealer = HandOf(Rank.Five, Rank.Nine, Rank.King);

        var result = _evaluator.Evaluate(player, dealer);

        Assert.Equal(Outcome.PlayerWins, result);
    }

    [Fact]
    public void DealerHigher()
    {
        var player = HandOf(Rank.Ten, Rank.Three);
        var dealer = HandOf(Rank.Nine, Rank.King);

        var result = _evaluator.Evaluate(player, dealer);

        Assert.Equal(Outcome.DealerWins, result);
    }

    [Fact]
    public void PlayerHigher()
    {
        var player = HandOf(Rank.Nine, Rank.King);
        var dealer = HandOf(Rank.Ten, Rank.Eight);

        var result = _evaluator.Evaluate(player, dealer);

        Assert.Equal(Outcome.PlayerWins, result);
    }

    [Fact]
    public void EqualHands()
    {
        var player = HandOf(Rank.Nine, Rank.Eight);
        var dealer = HandOf(Rank.Ten, Rank.Seven);

        var result = _evaluator.Evaluate(player, dealer);

        Assert.Equal(Outcome.Push, result);
    }

    [Fact]
    public void PlayerBlackjack_DealerNormalHand()
    {
        var player = HandOf(Rank.King, Rank.Ace);
        var dealer = HandOf(Rank.Ten, Rank.Seven);

        var result = _evaluator.Evaluate(player, dealer);

        Assert.Equal(Outcome.PlayerBlackjack, result);
    }

    [Fact]
    public void DealerBlackjack_PlayerNormalHand()
    {
        var player = HandOf(Rank.Nine, Rank.Ace);
        var dealer = HandOf(Rank.Queen, Rank.Ace);

        var result = _evaluator.Evaluate(player, dealer);

        Assert.Equal(Outcome.DealerBlackjack, result);
    }

    [Fact]
    public void BothBlackjack()
    {
        var player = HandOf(Rank.King, Rank.Ace);
        var dealer = HandOf(Rank.Queen, Rank.Ace);

        var result = _evaluator.Evaluate(player, dealer);

        Assert.Equal(Outcome.Push, result);
    }

    [Fact]
    public void DealerBlackjack_Player3Card21()
    {
        var player = HandOf(Rank.King, Rank.Nine, Rank.Two);
        var dealer = HandOf(Rank.Queen, Rank.Ace);

        var result = _evaluator.Evaluate(player, dealer);

        Assert.Equal(Outcome.DealerBlackjack, result);
    }

    [Fact]
    public void Player3Card21_DealerNormalHand()
    {
        var player = HandOf(Rank.King, Rank.Nine, Rank.Two);
        var dealer = HandOf(Rank.Seven, Rank.Ace);

        var result = _evaluator.Evaluate(player, dealer);

        Assert.Equal(Outcome.PlayerWins, result);
    }

    [Fact]
    public void PlayerBlackjack_Dealer3Card21()
    {
        var player = HandOf(Rank.King, Rank.Ace);
        var dealer = HandOf(Rank.Queen, Rank.Nine, Rank.Two);

        var result = _evaluator.Evaluate(player, dealer);

        Assert.Equal(Outcome.PlayerBlackjack, result);
    }

}