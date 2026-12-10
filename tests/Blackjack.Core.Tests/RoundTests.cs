namespace Blackjack.Core.Tests;

public class RoundTests
{
    // Builds a deck whose cards are drawn in the order given.
    // The opening deal goes player, dealer, player, dealer, so:
    // ranks[0] and ranks[2] go to the player, ranks[1] and ranks[3] to the dealer.
    private static Deck DeckOf(params Rank[] ranks)
    {
        return Deck.Stacked([.. ranks.Select(rank => new Card(rank, Suit.Spades))]);
    }

    [Fact]
    public void NewRound_DealsTwoCardsToEach()
    {
        var round = new Round(DeckOf(Rank.Two, Rank.Three, Rank.Four, Rank.Five));

        Assert.Equal(2, round.PlayerHand.Cards.Count);
        Assert.Equal(2, round.DealerHand.Cards.Count);
    }

    [Fact]
    public void NewRound_DealsAlternatingPlayerFirst()
    {
        var round = new Round(DeckOf(Rank.Two, Rank.Three, Rank.Four, Rank.Five));

        Assert.Equal([Rank.Two, Rank.Four], round.PlayerHand.Cards.Select(card => card.Rank));
        Assert.Equal([Rank.Three, Rank.Five], round.DealerHand.Cards.Select(card => card.Rank));
    }

    [Fact]
    public void NewRound_DrawsExactlyFourCards()
    {
        var deck = DeckOf(Rank.Two, Rank.Three, Rank.Four, Rank.Five, Rank.Six);

        _ = new Round(deck);

        Assert.Equal(1, deck.Count);
    }

    [Fact]
    public void NoBlackjack_RoundContinues()
    {
        // Player: 10 + 7 = 17. Dealer: 9 + 8 = 17.
        var round = new Round(DeckOf(Rank.Ten, Rank.Nine, Rank.Seven, Rank.Eight));

        Assert.False(round.IsOver);
        Assert.Null(round.Outcome);
    }

    [Fact]
    public void PlayerBlackjack_RoundEndsImmediately()
    {
        // Player: Ace + King. Dealer: 9 + 8.
        var round = new Round(DeckOf(Rank.Ace, Rank.Nine, Rank.King, Rank.Eight));

        Assert.True(round.IsOver);
        Assert.Equal(Outcome.PlayerBlackjack, round.Outcome);
    }

    [Fact]
    public void DealerBlackjack_RoundEndsImmediately()
    {
        // Player: 10 + 7. Dealer: Ace + Queen.
        var round = new Round(DeckOf(Rank.Ten, Rank.Ace, Rank.Seven, Rank.Queen));

        Assert.True(round.IsOver);
        Assert.Equal(Outcome.DealerBlackjack, round.Outcome);
    }

    [Fact]
    public void BothBlackjack_RoundEndsInPush()
    {
        // Player: Ace + King. Dealer: Ace + Queen.
        var round = new Round(DeckOf(Rank.Ace, Rank.Ace, Rank.King, Rank.Queen));

        Assert.True(round.IsOver);
        Assert.Equal(Outcome.Push, round.Outcome);
    }

    [Fact]
    public void NotEnoughCards_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => new Round(DeckOf(Rank.Two, Rank.Three)));
    }
}
