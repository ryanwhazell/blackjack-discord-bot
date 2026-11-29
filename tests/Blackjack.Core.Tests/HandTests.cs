using Blackjack.Core;

namespace Blackjack.Core.Tests;

public class HandTests
{
    [Fact]
    public void Cards_ExposesAddedCards()
    {
        var hand = new Hand();
        var card = new Card(Rank.Ace, Suit.Hearts);

        hand.Add(card);

        Assert.Equal([card], hand.Cards);
    }

    [Fact]
    public void EmptyHand_HasValueOfZero()
    {
        var hand = new Hand();

        Assert.Equal(0, hand.Value);
    }

    [Fact]
    public void NumberCards_CountAtFaceValue()
    {
        var hand = new Hand();

        hand.Add(new Card(Rank.Five, Suit.Hearts));
        hand.Add(new Card(Rank.Nine, Suit.Spades));

        Assert.Equal(14, hand.Value);
    }

    [Theory]
    [InlineData(Rank.Ten)]
    [InlineData(Rank.Jack)]
    [InlineData(Rank.Queen)]
    [InlineData(Rank.King)]
    public void TenAndFaceCards_CountAsTen(Rank rank)
    {
        var hand = new Hand();

        hand.Add(new Card(rank, Suit.Clubs));

        Assert.Equal(10, hand.Value);
    }

    // Suit never affects scoring, so this helper hides it and keeps tests readable.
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
    public void SingleAce_CountsAsEleven()
    {
        var hand = HandOf(Rank.Ace);

        Assert.Equal(11, hand.Value);
    }

    [Fact]
    public void AceAndKing_AreTwentyOne()
    {
        var hand = HandOf(Rank.Ace, Rank.King);

        Assert.Equal(21, hand.Value);
    }

    [Fact]
    public void Ace_CountsAsOne_WhenElevenWouldBust()
    {
        // 11 + 5 + 10 would be 26, so the Ace has to drop to 1: 1 + 5 + 10 = 16.
        var hand = HandOf(Rank.Ace, Rank.Five, Rank.King);

        Assert.Equal(16, hand.Value);
    }

    [Fact]
    public void TwoAces_AreTwelve()
    {
        // One Ace counts 11, the other 1. Both at 11 would be 22.
        var hand = HandOf(Rank.Ace, Rank.Ace);

        Assert.Equal(12, hand.Value);
    }

    [Fact]
    public void TwoAcesAndNine_AreTwentyOne()
    {
        var hand = HandOf(Rank.Ace, Rank.Ace, Rank.Nine);

        Assert.Equal(21, hand.Value);
    }

    [Fact]
    public void FourAces_AreFourteen()
    {
        var hand = HandOf(Rank.Ace, Rank.Ace, Rank.Ace, Rank.Ace);

        Assert.Equal(14, hand.Value);
    }

    [Fact]
    public void HandOfTwentyOne_IsNotBust()
    {
        var hand = HandOf(Rank.Ten, Rank.Five, Rank.Six);

        Assert.False(hand.IsBust);
    }

    [Fact]
    public void HandOfTwentyTwo_IsBust()
    {
        var hand = HandOf(Rank.Ten, Rank.Six, Rank.Six);

        Assert.True(hand.IsBust);
    }

    [Fact]
    public void Ace_DemotedToOne_PreventsBust()
    {
        // 1 + 5 + 10 = 16, so the hand is safe.
        var hand = HandOf(Rank.Ace, Rank.Five, Rank.King);

        Assert.False(hand.IsBust);
    }

    [Theory]
    [InlineData(Rank.Ten)]
    [InlineData(Rank.Jack)]
    [InlineData(Rank.Queen)]
    [InlineData(Rank.King)]
    public void AceAndTenValueCard_IsBlackjack(Rank tenValueRank)
    {
        var hand = HandOf(Rank.Ace, tenValueRank);

        Assert.True(hand.IsBlackjack);
    }

    [Fact]
    public void ThreeCardTwentyOne_IsNotBlackjack()
    {
        var hand = HandOf(Rank.Seven, Rank.Seven, Rank.Seven);

        Assert.False(hand.IsBlackjack);
    }

    [Fact]
    public void TwoCardsNotTwentyOne_IsNotBlackjack()
    {
        var hand = HandOf(Rank.King, Rank.Nine);

        Assert.False(hand.IsBlackjack);
    }

    [Fact]
    public void AceCountedAsEleven_IsSoft()
    {
        // Ace + 6 = soft 17.
        var hand = HandOf(Rank.Ace, Rank.Six);

        Assert.True(hand.IsSoft);
    }

    [Fact]
    public void AceForcedToOne_IsNotSoft()
    {
        // 1 + 6 + 10 = hard 17. The Ace can't count as 11 without busting.
        var hand = HandOf(Rank.Ace, Rank.Six, Rank.Ten);

        Assert.False(hand.IsSoft);
    }

    [Fact]
    public void HandWithoutAce_IsNotSoft()
    {
        var hand = HandOf(Rank.Ten, Rank.Seven);

        Assert.False(hand.IsSoft);
    }
}
