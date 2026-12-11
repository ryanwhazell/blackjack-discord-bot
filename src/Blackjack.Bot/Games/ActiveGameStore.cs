using System.Collections.Concurrent;

using Blackjack.Core;

namespace Blackjack.Bot.Games;

/// <summary>
/// Keeps every solo game that is still being played, at most one per player.
/// Registered as a singleton, because Discord.Net creates a new module object for every interaction:
/// anything that must survive between a command and its button clicks has to live here.
/// </summary>
/// <remarks>
/// Games are held in memory only, so a bot restart ends them. Persistence comes with the chips work.
/// </remarks>
public sealed class ActiveGameStore
{
    // ConcurrentDictionary because Discord events can arrive on several threads at once.
    private readonly ConcurrentDictionary<ulong, ActiveGame> _games = new();

    /// <summary>
    /// Starts tracking a new game for the player. An unfinished earlier game is replaced:
    /// its buttons stop working, because its ID no longer matches.
    /// </summary>
    public ActiveGame Start(ulong playerId, Round round)
    {
        var game = new ActiveGame(Guid.NewGuid(), playerId, round);
        _games[playerId] = game;
        return game;
    }

    /// <summary>
    /// Finds the player's game, but only if it is the one with this ID.
    /// Returns null for someone else's game, a replaced game, or a finished game.
    /// </summary>
    public ActiveGame? Find(ulong playerId, Guid gameId)
    {
        return _games.TryGetValue(playerId, out var game) && game.Id == gameId ? game : null;
    }

    /// <summary>Stops tracking a finished game.</summary>
    /// <returns>
    /// True if this call ended it; false if it had already been ended (or replaced).
    /// Only one caller ever gets true, so whoever does can safely pay out, exactly once.
    /// </returns>
    public bool TryEnd(ActiveGame game)
    {
        // Removes the entry only if it is still this exact game, never a newer one the player has started since.
        return _games.TryRemove(new KeyValuePair<ulong, ActiveGame>(game.PlayerId, game));
    }
}
