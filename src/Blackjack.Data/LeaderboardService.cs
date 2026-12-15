using Microsoft.EntityFrameworkCore;

namespace Blackjack.Data;

/// <summary>One line of a leaderboard: a player and their balance.</summary>
public sealed record LeaderboardEntry(ulong PlayerId, int Balance);

/// <summary>
/// Reads leaderboards. A server's leaderboard ranks the players who have used the bot in that server
/// (see <see cref="PlayerAccountService.RecordGuildAsync"/>) by their balance.
/// </summary>
/// <remarks>
/// Like <see cref="PlayerAccountService"/>, each method opens its own short-lived DbContext,
/// so this service is safe to register as a singleton.
/// </remarks>
public sealed class LeaderboardService(IDbContextFactory<BlackjackDbContext> contextFactory)
{
    /// <summary>The server's top players, highest balance first.</summary>
    /// <param name="count">How many players to return at most, such as 5 for a top 5.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> is zero or negative.</exception>
    public async Task<IReadOnlyList<LeaderboardEntry>> GetTopPlayersAsync(
        ulong guildId, int count, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        return await TopPlayers(db, guildId, count).ToListAsync(cancellationToken);
    }

    /// <summary>
    /// The query behind the leaderboard. Shared with <see cref="WeeklyResetService"/>, which runs it
    /// inside its own transaction, so the final results always use the same ranking as /leaderboard.
    /// </summary>
    internal static IQueryable<LeaderboardEntry> TopPlayers(BlackjackDbContext db, ulong guildId, int count)
    {
        // Joins PlayerGuilds to Players: "the players recorded for this server, with their balances".
        // EF Core turns this whole query into a single SQL statement, so only the top rows leave the database.
        return db.PlayerGuilds
            .Where(pg => pg.GuildId == guildId)
            .Join(db.Players, pg => pg.DiscordUserId, p => p.DiscordUserId, (pg, p) => p)
            .OrderByDescending(p => p.Balance)
            // Players with the same balance need some fixed order, or they could swap places between
            // two looks at the leaderboard. Whoever has the lower Discord ID (an older account) goes first.
            // SQLite has no unsigned numbers, so EF Core won't sort by a ulong directly. Discord IDs always
            // fit in a long (they won't need the 64th bit for centuries), so sorting them as longs is safe.
            .ThenBy(p => (long)p.DiscordUserId)
            .Take(count)
            .Select(p => new LeaderboardEntry(p.DiscordUserId, p.Balance));
    }
}
