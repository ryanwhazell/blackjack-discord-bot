namespace Blackjack.Core;

public sealed class Hand
{
    private readonly List<Card> _cards = [];

    public IReadOnlyList<Card> Cards => _cards;

    public int Value => IsSoft ? HardTotal + 10 : HardTotal;

    public bool IsSoft => _cards.Any(card => card.Rank == Rank.Ace) && HardTotal + 10 <= 21;

    public bool IsBust => Value > 21;

    public bool IsBlackjack => _cards.Count == 2 && Value == 21;

    public void Add(Card card) => _cards.Add(card);

    private int HardTotal => _cards.Sum(card => CardValue(card));

    private static int CardValue(Card card) => Math.Min((int)card.Rank, 10);
}
