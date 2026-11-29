using Blackjack.Core;

namespace Blackjack.Core.Tests;

public class DeckTests
{
    [Fact]
    public void NewDeck_ContainsFiftyTwoCards()
    {
        var deck = new Deck();

        Assert.Equal(52, deck.Count);
    }

    [Fact]
    public void NewDeck_ContainsFiftyTwoUniqueCards()
    {
        var deck = new Deck();

        var drawn = Enumerable.Range(0, 52).Select(_ => deck.Draw()).ToList();

        Assert.Equal(52, drawn.Distinct().Count());
    }

    [Fact]
    public void Draw_ReducesCountByOne()
    {
        var deck = new Deck();

        deck.Draw();

        Assert.Equal(51, deck.Count);
    }

    [Fact]
    public void Draw_OnEmptyDeck_Throws()
    {
        var deck = new Deck();
        for (var i = 0; i < 52; i++)
        {
            deck.Draw();
        }

        Assert.Throws<InvalidOperationException>(() => deck.Draw());
    }

    [Fact]
    public void Shuffle_KeepsAllFiftyTwoCards()
    {
        var deck = new Deck(new Random(1));

        deck.Shuffle();

        var drawn = Enumerable.Range(0, 52).Select(_ => deck.Draw()).ToList();
        Assert.Equal(52, drawn.Distinct().Count());
    }

    [Fact]
    public void Shuffle_WithSameSeed_ProducesSameOrder()
    {
        var first = new Deck(new Random(42));
        var second = new Deck(new Random(42));

        first.Shuffle();
        second.Shuffle();

        for (var i = 0; i < 52; i++)
        {
            Assert.Equal(first.Draw(), second.Draw());
        }
    }

    [Fact]
    public void Shuffle_ChangesTheOrder()
    {
        var unshuffled = new Deck(new Random(42));
        var shuffled = new Deck(new Random(42));

        shuffled.Shuffle();

        var original = Enumerable.Range(0, 52).Select(_ => unshuffled.Draw()).ToList();
        var result = Enumerable.Range(0, 52).Select(_ => shuffled.Draw()).ToList();
        Assert.NotEqual(original, result);
    }
}
