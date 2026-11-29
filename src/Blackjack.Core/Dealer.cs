namespace Blackjack.Core;

public sealed class Dealer
{
    private const int StandThreshold = 17;

    public bool WillHit(Hand hand) => hand.Value < StandThreshold;
}
