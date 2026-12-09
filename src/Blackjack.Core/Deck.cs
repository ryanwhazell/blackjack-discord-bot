namespace Blackjack.Core;

public sealed class Deck
{
    private readonly List<Card> _cards;
    private readonly Random _random;

    public Deck(Random? random = null)
    {
        _random = random ?? Random.Shared;
        _cards =
        [
            .. from suit in Enum.GetValues<Suit>()
               from rank in Enum.GetValues<Rank>()
               select new Card(rank, suit)
        ];
    }

    public int Count => _cards.Count;

    public void Shuffle()
    {
        // Fisher-Yates: walk backwards, swapping each card with a random earlier one.
        // Fisher-Yates is the standard algorithm for shuffling a list so that every possible ordering is equally likely.
        // Very important for a card-based game, like this.
        for (var i = _cards.Count - 1; i > 0; i--)
        {
            var j = _random.Next(i + 1);
            (_cards[i], _cards[j]) = (_cards[j], _cards[i]);
        }
    }

    public Card Draw()
    {
        if (_cards.Count == 0)
        {
            throw new InvalidOperationException("The deck is empty.");
        }

        var card = _cards[^1];
        _cards.RemoveAt(_cards.Count - 1);
        return card;
    }

    private Deck(List<Card> cards, Random random)
    {
        _cards = cards;
        _random = random;
    }

    public static Deck Stacked(params Card[] cards)
    {
        // Draw() takes from the end of the list, so reverse a copy:
        // the first card listed becomes the first card drawn.
        var ordered = new List<Card>(cards);
        ordered.Reverse();

        return new Deck(ordered, Random.Shared);
    }
}
