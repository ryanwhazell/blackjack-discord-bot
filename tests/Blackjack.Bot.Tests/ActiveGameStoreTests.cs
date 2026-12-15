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

    // For tests that just need the player to have a game in progress.
    private ActiveGame StartGame(ulong playerId)
    {
        Assert.True(_store.TryStart(playerId, NewRound(), out var game));
        return game;
    }

    [Fact]
    public void TryStart_NoGameInProgress_StartsOne()
    {
        var round = NewRound();

        var started = _store.TryStart(Alice, round, out var game);

        Assert.True(started);
        Assert.Same(round, game.Round);
        Assert.Same(game, _store.FindCurrent(Alice));
    }

    [Fact]
    public void TryStart_GameInProgress_RefusesAndReturnsTheExistingGame()
    {
        var first = StartGame(Alice);

        var started = _store.TryStart(Alice, NewRound(), out var game);

        // The player is shown their existing game again, and it keeps working.
        Assert.False(started);
        Assert.Same(first, game);
        Assert.Same(first, _store.Find(Alice, first.Id));
    }

    [Fact]
    public void TryStart_AfterGameEnded_StartsANewOne()
    {
        var first = StartGame(Alice);
        _store.TryEnd(first);

        var started = _store.TryStart(Alice, NewRound(), out var second);

        Assert.True(started);
        Assert.NotSame(first, second);
    }

    [Fact]
    public void FindCurrent_NoGame_ReturnsNull()
    {
        Assert.Null(_store.FindCurrent(Alice));
    }

    [Fact]
    public void Find_PlayersOwnGame_ReturnsIt()
    {
        var game = StartGame(Alice);

        Assert.Same(game, _store.Find(Alice, game.Id));
    }

    [Fact]
    public void Find_SomeoneElsesGame_ReturnsNull()
    {
        // Bob clicks a button on Alice's game message.
        var game = StartGame(Alice);

        Assert.Null(_store.Find(Bob, game.Id));
    }

    [Fact]
    public void TryEnd_RemovesTheGame()
    {
        var game = StartGame(Alice);

        var ended = _store.TryEnd(game);

        Assert.True(ended);
        Assert.Null(_store.Find(Alice, game.Id));
        Assert.Null(_store.FindCurrent(Alice));
    }

    [Fact]
    public void TryEnd_Twice_OnlySucceedsOnce()
    {
        // Two clicks finishing the same game must not both be told to pay out.
        var game = StartGame(Alice);

        Assert.True(_store.TryEnd(game));
        Assert.False(_store.TryEnd(game));
    }

    [Fact]
    public void TryEnd_OldGame_KeepsTheNewerOne()
    {
        // A late click on Alice's finished game arrives after she has started a new one.
        var oldGame = StartGame(Alice);
        _store.TryEnd(oldGame);
        var newGame = StartGame(Alice);

        var ended = _store.TryEnd(oldGame);

        Assert.False(ended);
        Assert.Same(newGame, _store.Find(Alice, newGame.Id));
    }

    [Fact]
    public void Clear_EndsEveryGame_SoNoneCanPayOut()
    {
        var alices = StartGame(Alice);
        var bobs = StartGame(Bob);

        _store.Clear();

        // TryEnd returning false is what stops a finished round from being paid.
        Assert.False(_store.TryEnd(alices));
        Assert.False(_store.TryEnd(bobs));
    }

    [Fact]
    public void PlayersGamesAreIndependent()
    {
        var alices = StartGame(Alice);
        var bobs = StartGame(Bob);

        _store.TryEnd(alices);

        Assert.Same(bobs, _store.Find(Bob, bobs.Id));
    }
}
