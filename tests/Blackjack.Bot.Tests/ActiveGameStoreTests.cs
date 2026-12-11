using Blackjack.Bot.Games;
using Blackjack.Core;

namespace Blackjack.Bot.Tests;

public class ActiveGameStoreTests
{
    private const ulong Alice = 1;
    private const ulong Bob = 2;

    private readonly ActiveGameStore _store = new();

    // The cards don't matter here, only that the round is still in play (no blackjack on the deal).
    private static Round NewRound()
    {
        var deck = Deck.Stacked(
            new Card(Rank.Ten, Suit.Spades),
            new Card(Rank.Nine, Suit.Spades),
            new Card(Rank.Seven, Suit.Spades),
            new Card(Rank.Eight, Suit.Spades));

        return new Round(deck, 1);
    }

    [Fact]
    public void Find_PlayersOwnGame_ReturnsIt()
    {
        var game = _store.Start(Alice, NewRound());

        Assert.Same(game, _store.Find(Alice, game.Id));
    }

    [Fact]
    public void Find_SomeoneElsesGame_ReturnsNull()
    {
        // Bob clicks a button on Alice's game message.
        var game = _store.Start(Alice, NewRound());

        Assert.Null(_store.Find(Bob, game.Id));
    }

    [Fact]
    public void Start_AgainReplacesEarlierGame()
    {
        var first = _store.Start(Alice, NewRound());
        var second = _store.Start(Alice, NewRound());

        // Buttons on the first message no longer work; the new game's do.
        Assert.Null(_store.Find(Alice, first.Id));
        Assert.Same(second, _store.Find(Alice, second.Id));
    }

    [Fact]
    public void TryEnd_RemovesTheGame()
    {
        var game = _store.Start(Alice, NewRound());

        var ended = _store.TryEnd(game);

        Assert.True(ended);
        Assert.Null(_store.Find(Alice, game.Id));
    }

    [Fact]
    public void TryEnd_Twice_OnlySucceedsOnce()
    {
        // Two clicks finishing the same game must not both be told to pay out.
        var game = _store.Start(Alice, NewRound());

        Assert.True(_store.TryEnd(game));
        Assert.False(_store.TryEnd(game));
    }

    [Fact]
    public void TryEnd_OldGame_KeepsTheNewerOne()
    {
        // Alice started a new game before the old one was cleaned up.
        var oldGame = _store.Start(Alice, NewRound());
        var newGame = _store.Start(Alice, NewRound());

        var ended = _store.TryEnd(oldGame);

        Assert.False(ended);
        Assert.Same(newGame, _store.Find(Alice, newGame.Id));
    }

    [Fact]
    public void PlayersGamesAreIndependent()
    {
        var alices = _store.Start(Alice, NewRound());
        var bobs = _store.Start(Bob, NewRound());

        _store.TryEnd(alices);

        Assert.Same(bobs, _store.Find(Bob, bobs.Id));
    }
}
