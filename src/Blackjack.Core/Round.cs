namespace Blackjack.Core;

/// <summary>
/// One round of blackjack between a single player and the dealer.
/// Creating a round deals the opening cards and checks for blackjack straight away.
/// </summary>
public sealed class Round
{
    private readonly Deck _deck;
    private readonly OutcomeEvaluator _evaluator = new();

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
