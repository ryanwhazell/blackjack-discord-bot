namespace Blackjack.Core;

public sealed class OutcomeEvaluator
{
    public Outcome Evaluate(Hand player, Hand dealer)
    {
        if (player.IsBust)
        {
            return Outcome.DealerWins;
        }
        else if (player.IsBlackjack && dealer.IsBlackjack)
        {
            return Outcome.Push;
        }
        else if (player.IsBlackjack && !dealer.IsBlackjack)
        {
            return Outcome.PlayerBlackjack;
        }
        else if (!player.IsBlackjack && dealer.IsBlackjack)
        {
            return Outcome.DealerBlackjack;
        }
        else if (dealer.IsBust)
        {
            return Outcome.PlayerWins;
        }
        else if (player.Value < dealer.Value)
        {
            return Outcome.DealerWins;
        }
        else if (player.Value > dealer.Value)
        {
            return Outcome.PlayerWins;
        }
        else
        {
            return Outcome.Push;
        }

        // Gotta build the rest of the checks
    }
}
