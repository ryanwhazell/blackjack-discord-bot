using Blackjack.Core;

namespace Blackjack.Core.Tests;

public class DealerTests
{
    private readonly Dealer _dealer = new();

    // Suit never affects scoring, so this helper hides it and keeps tests readable. Copied from HandTests.cs.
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
    public void DealerStandsOn_Seventeen()
    {
        var hand = HandOf(Rank.Ten, Rank.Seven);

        Assert.False(_dealer.WillHit(hand));
    }

    [Fact]
    public void DealerHitsUnder_Seventeen()
    {
        var hand = HandOf(Rank.Ten, Rank.Six);

        Assert.True(_dealer.WillHit(hand));
    }

    [Fact]
    public void DealerStandsOn_SoftSeventeen()
    {
        var hand = HandOf(Rank.Ace, Rank.Six);

        Assert.False(_dealer.WillHit(hand));
    }
}
