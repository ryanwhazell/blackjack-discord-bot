namespace Blackjack.Core;

public sealed class Hand
{
    private readonly List<Card> _cards = [];

    public int Value => IsSoft ? HardTotal + 10 : HardTotal;

    // Check if Aces should be hard (1) or soft (11).
    public bool IsSoft => _cards.Any(card => card.Rank == Rank.Ace) && HardTotal + 10 <= 21;

    // Check for a bust.
    public bool IsBust => Value > 21;

    // Check for Blackjack.
    public bool IsBlackjack => _cards.Count == 2 && Value == 21;

    public void Add(Card card) => _cards.Add(card);

    // Every card at its base value, so each Ace counts as 1.
    private int HardTotal => _cards.Sum(card => CardValue(card));

    // Cap face cards at 10, while still allowing Aces to be soft.
    private static int CardValue(Card card) => Math.Min((int)card.Rank, 10);
}
