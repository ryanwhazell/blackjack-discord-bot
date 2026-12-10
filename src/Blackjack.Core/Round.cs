namespace Blackjack.Core;

/// <summary>
/// One round of blackjack between a single player and the dealer.
/// Creating a round deals the opening cards and checks for blackjack straight away.
/// The player then calls <see cref="Hit"/> and <see cref="Stand"/> until <see cref="IsOver"/> is true.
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
    public Round(Deck deck)
    {
        _deck = deck;
        DealOpeningCards();
        CheckForBlackjack();
    }

    public Hand PlayerHand { get; } = new();

    public Hand DealerHand { get; } = new();

    /// <summary>The result, or null while the round is still being played.</summary>
    public Outcome? Outcome { get; private set; }

    public bool IsOver => Outcome is not null;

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
        // OutcomeEvaluator already knows how to rank blackjack against blackjack (a push),
        // so the round only decides *when* to evaluate, not *what* the result is.
        if (PlayerHand.IsBlackjack || DealerHand.IsBlackjack)
        {
            Outcome = _evaluator.Evaluate(PlayerHand, DealerHand);
        }
    }
}
