using System.Collections.Concurrent;

using Blackjack.Core;

namespace Blackjack.Bot.Games;

/// <summary>
/// Keeps every solo game that is still being played, at most one per player.
/// Registered as a singleton, because Discord.Net creates a new module object for every interaction:
/// anything that must survive between a command and its button clicks has to live here.
/// </summary>
/// <remarks>
/// Games are held in memory only, so a bot restart ends them, and their bets are lost.
/// </remarks>
public sealed class ActiveGameStore
{
    // ConcurrentDictionary because Discord events can arrive on several threads at once.
    private readonly ConcurrentDictionary<ulong, ActiveGame> _games = new();

    /// <summary>
    /// Starts tracking a new game for the player, unless they already have one in progress.
    /// A player must finish or leave their game before starting another.
    /// </summary>
    /// <param name="game">
    /// The new game if one was started; otherwise the game the player already has, so it can be shown to them again.
    /// </param>
    /// <returns>True if a new game was started; false if the player already had one.</returns>
    public bool TryStart(ulong playerId, Round round, out ActiveGame game)
    {
        var newGame = new ActiveGame(Guid.NewGuid(), playerId, round);

        // GetOrAdd checks for an existing game and adds the new one in a single step, so two commands
        // arriving at the same moment can't both start a game. It returns whichever game ends up stored:
        // ours if it was added, or the one that was already there.
        game = _games.GetOrAdd(playerId, newGame);

        return ReferenceEquals(game, newGame);
    }

    /// <summary>The player's game in progress, or null if they don't have one.</summary>
    public ActiveGame? FindCurrent(ulong playerId)
    {
        return _games.TryGetValue(playerId, out var game) ? game : null;
    }

    /// <summary>
    /// Finds the player's game, but only if it is the one with this ID.
    /// Returns null for someone else's game or a finished game.
    /// </summary>
    public ActiveGame? Find(ulong playerId, Guid gameId)
    {
        return _games.TryGetValue(playerId, out var game) && game.Id == gameId ? game : null;
    }

    /// <summary>Stops tracking a game, because it finished or the player left it.</summary>
    /// <returns>
    /// True if this call ended it; false if it had already been ended.
    /// Only one caller ever gets true, so whoever does can safely pay out, exactly once.
    /// </returns>
    public bool TryEnd(ActiveGame game)
    {
        // Removes the entry only if it is still this exact game, never a newer one the player has started since.
        return _games.TryRemove(new KeyValuePair<ulong, ActiveGame>(game.PlayerId, game));
    }

    /// <summary>
    /// Ends every game without paying anything out, for the weekly reset. Pressing a button on one
    /// afterwards tells the player the game has finished.
    /// </summary>
    public void Clear() => _games.Clear();
}
