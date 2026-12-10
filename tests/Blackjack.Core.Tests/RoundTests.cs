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

    // ---- Hit ----

    [Fact]
    public void Hit_AddsCardToPlayer_RoundContinues()
    {
        // Player: 10 + 2 = 12, hits a 3 = 15. Dealer: 9 + 8.
        var round = new Round(DeckOf(Rank.Ten, Rank.Nine, Rank.Two, Rank.Eight, Rank.Three));

        round.Hit();

        Assert.Equal(3, round.PlayerHand.Cards.Count);
        Assert.Equal(15, round.PlayerHand.Value);
        Assert.False(round.IsOver);
    }

    [Fact]
    public void Hit_Bust_DealerWinsWithoutDrawing()
    {
        // Player: 10 + 6 = 16, hits a King = 26. Dealer: 9 + 5 = 14, would hit if they played.
        var round = new Round(DeckOf(Rank.Ten, Rank.Nine, Rank.Six, Rank.Five, Rank.King, Rank.Two));

        round.Hit();

        Assert.True(round.PlayerHand.IsBust);
        Assert.Equal(Outcome.DealerWins, round.Outcome);
        Assert.Equal(2, round.DealerHand.Cards.Count);
    }

    [Fact]
    public void Hit_ReachingTwentyOne_StandsAutomatically()
    {
        // Player: 10 + 5 = 15, hits a 6 = 21. Dealer: 10 + 7 = 17, stands.
        var round = new Round(DeckOf(Rank.Ten, Rank.Ten, Rank.Five, Rank.Seven, Rank.Six));

        round.Hit();

        Assert.True(round.IsOver);
        Assert.Equal(Outcome.PlayerWins, round.Outcome);
    }

    // ---- Stand ----

    [Fact]
    public void Stand_DealerDrawsUntilSeventeenOrMore()
    {
        // Player: 10 + 9 = 19. Dealer: 10 + 4 = 14, draws 2 (16), draws 3 (19), stands.
        var round = new Round(DeckOf(Rank.Ten, Rank.Ten, Rank.Nine, Rank.Four, Rank.Two, Rank.Three));

        round.Stand();

        Assert.Equal(4, round.DealerHand.Cards.Count);
        Assert.Equal(19, round.DealerHand.Value);
        Assert.Equal(Outcome.Push, round.Outcome);
    }

    [Fact]
    public void Stand_DealerAlreadyOnSeventeen_DoesNotDraw()
    {
        // Player: 10 + 9 = 19. Dealer: 10 + 7 = 17.
        var round = new Round(DeckOf(Rank.Ten, Rank.Ten, Rank.Nine, Rank.Seven, Rank.Two));

        round.Stand();

        Assert.Equal(2, round.DealerHand.Cards.Count);
        Assert.Equal(Outcome.PlayerWins, round.Outcome);
    }

    [Fact]
    public void Stand_DealerBusts_PlayerWins()
    {
        // Player: 10 + 8 = 18. Dealer: 10 + 6 = 16, draws a King = 26.
        var round = new Round(DeckOf(Rank.Ten, Rank.Ten, Rank.Eight, Rank.Six, Rank.King));

        round.Stand();

        Assert.True(round.DealerHand.IsBust);
        Assert.Equal(Outcome.PlayerWins, round.Outcome);
    }

    [Fact]
    public void Stand_DealerHigher_DealerWins()
    {
        // Player: 10 + 7 = 17. Dealer: 10 + 9 = 19.
        var round = new Round(DeckOf(Rank.Ten, Rank.Ten, Rank.Seven, Rank.Nine));

        round.Stand();

        Assert.Equal(Outcome.DealerWins, round.Outcome);
    }

    // ---- Acting on a finished round ----

    [Fact]
    public void HitOrStand_AfterOpeningBlackjack_Throws()
    {
        // Player: Ace + King.
        var round = new Round(DeckOf(Rank.Ace, Rank.Nine, Rank.King, Rank.Eight, Rank.Two));

        Assert.Throws<InvalidOperationException>(round.Hit);
        Assert.Throws<InvalidOperationException>(round.Stand);
    }

    [Fact]
    public void Hit_AfterBust_Throws()
    {
        // Player: 10 + 6, hits a King and busts.
        var round = new Round(DeckOf(Rank.Ten, Rank.Nine, Rank.Six, Rank.Five, Rank.King, Rank.Two));
        round.Hit();

        Assert.Throws<InvalidOperationException>(round.Hit);
    }

    [Fact]
    public void Stand_Twice_Throws()
    {
        // Player: 10 + 9. Dealer: 10 + 7.
        var round = new Round(DeckOf(Rank.Ten, Rank.Ten, Rank.Nine, Rank.Seven));
        round.Stand();

        Assert.Throws<InvalidOperationException>(round.Stand);
    }
}
