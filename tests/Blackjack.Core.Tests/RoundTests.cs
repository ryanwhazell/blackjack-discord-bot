namespace Blackjack.Core.Tests;

public class RoundTests
{
    // Most tests don't care about the bet, so they share one valid amount.
    private const int DefaultBet = 10;

    // Builds a round from cards drawn in the order given, with the default bet.
    // See DeckOf for which cards go to the player and which to the dealer.
    private static Round RoundOf(params Rank[] ranks)
    {
        return new Round(DeckOf(ranks), DefaultBet);
    }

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
        var round = RoundOf(Rank.Two, Rank.Three, Rank.Four, Rank.Five);

        Assert.Equal(2, round.PlayerHand.Cards.Count);
        Assert.Equal(2, round.DealerHand.Cards.Count);
    }

    [Fact]
    public void NewRound_DealsAlternatingPlayerFirst()
    {
        var round = RoundOf(Rank.Two, Rank.Three, Rank.Four, Rank.Five);

        Assert.Equal([Rank.Two, Rank.Four], round.PlayerHand.Cards.Select(card => card.Rank));
        Assert.Equal([Rank.Three, Rank.Five], round.DealerHand.Cards.Select(card => card.Rank));
    }

    [Fact]
    public void NewRound_DrawsExactlyFourCards()
    {
        var deck = DeckOf(Rank.Two, Rank.Three, Rank.Four, Rank.Five, Rank.Six);

        _ = new Round(deck, DefaultBet);

        Assert.Equal(1, deck.Count);
    }

    // ---- Bet ----

    [Fact]
    public void NewRound_KeepsTheBet()
    {
        var round = new Round(DeckOf(Rank.Two, Rank.Three, Rank.Four, Rank.Five), 25);

        Assert.Equal(25, round.Bet);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-50)]
    public void NewRound_BetNotPositive_Throws(int bet)
    {
        var deck = DeckOf(Rank.Two, Rank.Three, Rank.Four, Rank.Five);

        Assert.Throws<ArgumentOutOfRangeException>(() => new Round(deck, bet));

        // The bet is checked before dealing, so no cards were drawn.
        Assert.Equal(4, deck.Count);
    }

    // ---- Opening blackjack ----

    [Fact]
    public void NoBlackjack_RoundContinues()
    {
        // Player: 10 + 7 = 17. Dealer: 9 + 8 = 17.
        var round = RoundOf(Rank.Ten, Rank.Nine, Rank.Seven, Rank.Eight);

        Assert.False(round.IsOver);
        Assert.Null(round.Outcome);
    }

    [Fact]
    public void PlayerBlackjack_RoundEndsImmediately()
    {
        // Player: Ace + King. Dealer: 9 + 8.
        var round = RoundOf(Rank.Ace, Rank.Nine, Rank.King, Rank.Eight);

        Assert.True(round.IsOver);
        Assert.Equal(Outcome.PlayerBlackjack, round.Outcome);
    }

    [Fact]
    public void DealerBlackjack_RoundEndsImmediately()
    {
        // Player: 10 + 7. Dealer: Ace + Queen.
        var round = RoundOf(Rank.Ten, Rank.Ace, Rank.Seven, Rank.Queen);

        Assert.True(round.IsOver);
        Assert.Equal(Outcome.DealerBlackjack, round.Outcome);
    }

    [Fact]
    public void BothBlackjack_RoundEndsInPush()
    {
        // Player: Ace + King. Dealer: Ace + Queen.
        var round = RoundOf(Rank.Ace, Rank.Ace, Rank.King, Rank.Queen);

        Assert.True(round.IsOver);
        Assert.Equal(Outcome.Push, round.Outcome);
    }

    [Fact]
    public void NotEnoughCards_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => RoundOf(Rank.Two, Rank.Three));
    }

    // ---- Hit ----

    [Fact]
    public void Hit_AddsCardToPlayer_RoundContinues()
    {
        // Player: 10 + 2 = 12, hits a 3 = 15. Dealer: 9 + 8.
        var round = RoundOf(Rank.Ten, Rank.Nine, Rank.Two, Rank.Eight, Rank.Three);

        round.Hit();

        Assert.Equal(3, round.PlayerHand.Cards.Count);
        Assert.Equal(15, round.PlayerHand.Value);
        Assert.False(round.IsOver);
    }

    [Fact]
    public void Hit_Bust_DealerWinsWithoutDrawing()
    {
        // Player: 10 + 6 = 16, hits a King = 26. Dealer: 9 + 5 = 14, would hit if they played.
        var round = RoundOf(Rank.Ten, Rank.Nine, Rank.Six, Rank.Five, Rank.King, Rank.Two);

        round.Hit();

        Assert.True(round.PlayerHand.IsBust);
        Assert.Equal(Outcome.DealerWins, round.Outcome);
        Assert.Equal(2, round.DealerHand.Cards.Count);
    }

    [Fact]
    public void Hit_ReachingTwentyOne_StandsAutomatically()
    {
        // Player: 10 + 5 = 15, hits a 6 = 21. Dealer: 10 + 7 = 17, stands.
        var round = RoundOf(Rank.Ten, Rank.Ten, Rank.Five, Rank.Seven, Rank.Six);

        round.Hit();

        Assert.True(round.IsOver);
        Assert.Equal(Outcome.PlayerWins, round.Outcome);
    }

    // ---- Stand ----

    [Fact]
    public void Stand_DealerDrawsUntilSeventeenOrMore()
    {
        // Player: 10 + 9 = 19. Dealer: 10 + 4 = 14, draws 2 (16), draws 3 (19), stands.
        var round = RoundOf(Rank.Ten, Rank.Ten, Rank.Nine, Rank.Four, Rank.Two, Rank.Three);

        round.Stand();

        Assert.Equal(4, round.DealerHand.Cards.Count);
        Assert.Equal(19, round.DealerHand.Value);
        Assert.Equal(Outcome.Push, round.Outcome);
    }

    [Fact]
    public void Stand_DealerAlreadyOnSeventeen_DoesNotDraw()
    {
        // Player: 10 + 9 = 19. Dealer: 10 + 7 = 17.
        var round = RoundOf(Rank.Ten, Rank.Ten, Rank.Nine, Rank.Seven, Rank.Two);

        round.Stand();

        Assert.Equal(2, round.DealerHand.Cards.Count);
        Assert.Equal(Outcome.PlayerWins, round.Outcome);
    }

    [Fact]
    public void Stand_DealerBusts_PlayerWins()
    {
        // Player: 10 + 8 = 18. Dealer: 10 + 6 = 16, draws a King = 26.
        var round = RoundOf(Rank.Ten, Rank.Ten, Rank.Eight, Rank.Six, Rank.King);

        round.Stand();

        Assert.True(round.DealerHand.IsBust);
        Assert.Equal(Outcome.PlayerWins, round.Outcome);
    }

    [Fact]
    public void Stand_DealerHigher_DealerWins()
    {
        // Player: 10 + 7 = 17. Dealer: 10 + 9 = 19.
        var round = RoundOf(Rank.Ten, Rank.Ten, Rank.Seven, Rank.Nine);

        round.Stand();

        Assert.Equal(Outcome.DealerWins, round.Outcome);
    }

    // ---- Acting on a finished round ----

    [Fact]
    public void HitOrStand_AfterOpeningBlackjack_Throws()
    {
        // Player: Ace + King.
        var round = RoundOf(Rank.Ace, Rank.Nine, Rank.King, Rank.Eight, Rank.Two);

        Assert.Throws<InvalidOperationException>(round.Hit);
        Assert.Throws<InvalidOperationException>(round.Stand);
    }

    [Fact]
    public void Hit_AfterBust_Throws()
    {
        // Player: 10 + 6, hits a King and busts.
        var round = RoundOf(Rank.Ten, Rank.Nine, Rank.Six, Rank.Five, Rank.King, Rank.Two);
        round.Hit();

        Assert.Throws<InvalidOperationException>(round.Hit);
    }

    [Fact]
    public void Stand_Twice_Throws()
    {
        // Player: 10 + 9. Dealer: 10 + 7.
        var round = RoundOf(Rank.Ten, Rank.Ten, Rank.Nine, Rank.Seven);
        round.Stand();

        Assert.Throws<InvalidOperationException>(round.Stand);
    }

    // ---- CanDoubleDown ----

    [Fact]
    public void FreshRound_CanDoubleDown()
    {
        // Player: 10 + 8 = 18. Dealer: 10 + 6 = 16. No blackjack, so the round is in play.
        var round = RoundOf(Rank.Ten, Rank.Ten, Rank.Eight, Rank.Six);

        Assert.True(round.CanDoubleDown);
    }

    [Fact]
    public void AfterHit_CannotDoubleDown()
    {
        // Player: 2 + 3 = 5, hits a 4 = 9. Still in play, but now holds three cards.
        var round = RoundOf(Rank.Two, Rank.Ten, Rank.Three, Rank.Seven, Rank.Four);

        round.Hit();

        Assert.False(round.IsOver);
        Assert.False(round.CanDoubleDown);
    }

    [Fact]
    public void AfterStand_CannotDoubleDown()
    {
        // Player: 10 + 9 = 19. Dealer: 10 + 7 = 17. Still two cards, but the round is over.
        var round = RoundOf(Rank.Ten, Rank.Ten, Rank.Nine, Rank.Seven);

        round.Stand();

        Assert.Equal(2, round.PlayerHand.Cards.Count);
        Assert.False(round.CanDoubleDown);
    }

    [Fact]
    public void OpeningBlackjack_CannotDoubleDown()
    {
        // Player: Ace + King. Two cards, but the round ended on the deal.
        var round = RoundOf(Rank.Ace, Rank.Nine, Rank.King, Rank.Eight);

        Assert.False(round.CanDoubleDown);
    }

    // ---- DoubleDown ----

    [Fact]
    public void DoubleDown_DoublesTheBet()
    {
        // Player: 5 + 6 = 11, doubles and draws a 9 = 20. Dealer: 10 + 7 = 17.
        var round = RoundOf(Rank.Five, Rank.Ten, Rank.Six, Rank.Seven, Rank.Nine);

        round.DoubleDown();

        Assert.Equal(DefaultBet * 2, round.Bet);
    }

    [Fact]
    public void DoubleDown_KeepsInitialBet()
    {
        // Same cards as above: Bet doubles, but InitialBet still shows what the round started with.
        var round = RoundOf(Rank.Five, Rank.Ten, Rank.Six, Rank.Seven, Rank.Nine);

        round.DoubleDown();

        Assert.Equal(DefaultBet, round.InitialBet);
    }

    [Fact]
    public void DoubleDown_TakesOneCardThenDealerPlays()
    {
        // Player: 5 + 6 = 11, doubles and draws a 9 = 20.
        // Dealer: 10 + 4 = 14, draws a 3 = 17, stands.
        var round = RoundOf(Rank.Five, Rank.Ten, Rank.Six, Rank.Four, Rank.Nine, Rank.Three);

        round.DoubleDown();

        Assert.Equal(3, round.PlayerHand.Cards.Count);
        Assert.Equal(3, round.DealerHand.Cards.Count);
        Assert.True(round.IsOver);
        Assert.Equal(Outcome.PlayerWins, round.Outcome);
    }

    [Fact]
    public void DoubleDown_Bust_DealerWinsWithoutDrawing()
    {
        // Player: 10 + 6 = 16, doubles and draws a King = 26. Dealer: 9 + 5 = 14, would hit if they played.
        var round = RoundOf(Rank.Ten, Rank.Nine, Rank.Six, Rank.Five, Rank.King, Rank.Two);

        round.DoubleDown();

        Assert.Equal(Outcome.DealerWins, round.Outcome);
        Assert.Equal(2, round.DealerHand.Cards.Count);
        Assert.Equal(DefaultBet * 2, round.Bet);
    }

    [Fact]
    public void DoubleDown_AfterHit_ThrowsAndChangesNothing()
    {
        // Player: 2 + 3 = 5, hits a 4 = 9. Three cards, so doubling is no longer allowed.
        var round = RoundOf(Rank.Two, Rank.Ten, Rank.Three, Rank.Seven, Rank.Four, Rank.Five);
        round.Hit();

        Assert.Throws<InvalidOperationException>(round.DoubleDown);
        Assert.Equal(DefaultBet, round.Bet);
        Assert.Equal(3, round.PlayerHand.Cards.Count);
    }

    [Fact]
    public void DoubleDown_AfterOpeningBlackjack_Throws()
    {
        // Player: Ace + King. The round ended on the deal.
        var round = RoundOf(Rank.Ace, Rank.Nine, Rank.King, Rank.Eight, Rank.Two);

        Assert.Throws<InvalidOperationException>(round.DoubleDown);
        Assert.Equal(DefaultBet, round.Bet);
    }
}
