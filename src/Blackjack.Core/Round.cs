namespace Blackjack.Core;

/// <summary>
/// One round of blackjack between a single player and the dealer.
/// Creating a round deals the opening cards and checks for blackjack straight away.
/// The player then calls <see cref="Hit"/>, <see cref="Stand"/> or <see cref="DoubleDown"/> until <see cref="IsOver"/> is true.
/// </summary>
public sealed class Round
{
    private readonly Deck _deck;
    private readonly OutcomeEvaluator _evaluator = new();
    private readonly Dealer _dealer = new();

    /// <param name="deck">
    /// The deck to deal from. The round does not shuffle it: pass a shuffled deck
    /// for real play, or a <see cref="Deck.Stacked"/> deck in tests.
    /// </param>
    /// <param name="bet">The number of chips the player stakes on this round. Must be greater than zero.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="bet"/> is zero or negative.</exception>
    public Round(Deck deck, int bet)
    {
        // Validate before dealing, so an invalid round never draws cards from the deck.
        // The Discord front end should stop bad bets first; this is the last line of defense.
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bet);

        _deck = deck;
        InitialBet = bet;
        Bet = bet;
        DealOpeningCards();
        CheckForBlackjack();
    }

    public Hand PlayerHand { get; } = new();

    public Hand DealerHand { get; } = new();

    /// <summary>The result, or null while the round is still being played.</summary>
    public Outcome? Outcome { get; private set; }

    /// <summary>The chips at stake. Only the round itself can change it, for example when doubling down.</summary>
    public int Bet { get; private set; }

    /// <summary>
    /// The bet the round started with. Unlike <see cref="Bet"/>, it never changes, even after doubling down,
    /// so it can be used to offer the same bet again in a new round.
    /// </summary>
    public int InitialBet { get; }

    public bool IsOver => Outcome is not null;

    /// <summary>True while the player holds only their first two cards and the round is in play.</summary>
    public bool CanDoubleDown => PlayerHand.Cards.Count == 2 && !IsOver;

    /// <summary>
    /// The player takes one more card. Going over 21 ends the round at once;
    /// reaching exactly 21 stands automatically, since no further card can help.
    /// </summary>
    /// <exception cref="InvalidOperationException">The round is already over.</exception>
    public void Hit()
    {
        EnsureInPlay();

        PlayerHand.Add(_deck.Draw());

        if (PlayerHand.IsBust)
        {
            // The dealer does not play out their hand against a bust player: the player has already lost.
            Outcome = _evaluator.Evaluate(PlayerHand, DealerHand);
        }
        else if (PlayerHand.Value == 21)
        {
            Stand();
        }
    }

    /// <summary>
    /// The player keeps their hand. The dealer then plays out theirs and the round is settled.
    /// </summary>
    /// <exception cref="InvalidOperationException">The round is already over.</exception>
    public void Stand()
    {
        EnsureInPlay();

        PlayDealerTurn();
        Outcome = _evaluator.Evaluate(PlayerHand, DealerHand);
    }

    /// <summary>
    /// The player doubles their bet, takes exactly one more card, and then stands.
    /// If that card busts them, the round ends at once, as with <see cref="Hit"/>.
    /// </summary>
    /// <exception cref="InvalidOperationException"><see cref="CanDoubleDown"/> is false.</exception>
    public void DoubleDown()
    {
        // Checked before anything changes, so a refused double down leaves the bet and hand untouched.
        if (!CanDoubleDown)
        {
            throw new InvalidOperationException("You can only double down on your first two cards, while the round is in play.");
        }

        Bet *= 2;
        PlayerHand.Add(_deck.Draw());

        if (PlayerHand.IsBust)
        {
            Outcome = _evaluator.Evaluate(PlayerHand, DealerHand);
        }
        else
        {
            // Unlike Hit, the player gets no further choice: one card, then the dealer plays.
            Stand();
        }
    }

    private void EnsureInPlay()
    {
        // Guards against acting on a finished round, for example a late button press in Discord.
        if (IsOver)
        {
            throw new InvalidOperationException("The round is already over.");
        }
    }

    private void PlayDealerTurn()
    {
        // The dealer has no choices: they follow the house rule in Dealer until it says stop.
        while (_dealer.WillHit(DealerHand))
        {
            DealerHand.Add(_deck.Draw());
        }
    }

    private void DealOpeningCards()
    {
        // Real tables deal one card at a time, alternating: player, dealer, player, dealer.
        // The order matters for stacked-deck tests, which list cards in draw order.
        PlayerHand.Add(_deck.Draw());
        DealerHand.Add(_deck.Draw());
        PlayerHand.Add(_deck.Draw());
        DealerHand.Add(_deck.Draw());
    }

    private void CheckForBlackjack()
    {
        // A blackjack on either side ends the round before anyone acts.
        if (PlayerHand.IsBlackjack || DealerHand.IsBlackjack)
        {
            Outcome = _evaluator.Evaluate(PlayerHand, DealerHand);
        }
    }
}
