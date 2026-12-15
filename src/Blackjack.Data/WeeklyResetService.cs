using Microsoft.EntityFrameworkCore;

namespace Blackjack.Data;

/// <summary>One server's final standings for the week, and the channel to post them in.</summary>
public sealed record WeeklyResult(ulong GuildId, ulong ChannelId, IReadOnlyList<LeaderboardEntry> TopPlayers);

/// <summary>
/// Starts a new week: takes each server's final standings, then sets every balance back to zero.
/// </summary>
public sealed class WeeklyResetService(IDbContextFactory<BlackjackDbContext> contextFactory)
{
    /// <summary>
    /// Runs the reset for this week, unless it has already been done. Safe to call as often as you like.
    /// </summary>
    /// <param name="weekStart">The Monday the current week started on. The caller works this out, as with the daily allowance.</param>
    /// <param name="topCount">How many players to include in each server's results.</param>
    /// <returns>
    /// The results to announce, for servers that chose a channel and have a player with chips.
    /// Null if there was nothing to reset.
    /// </returns>
    public async Task<IReadOnlyList<WeeklyResult>?> TryResetAsync(
        DateOnly weekStart, int topCount, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        // Everything up to CommitAsync happens completely or not at all. No bet or payout can land between
        // reading the standings and wiping the balances, and a crash halfway through undoes the lot.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        if (await db.WeeklyResets.AnyAsync(reset => reset.WeekStart >= weekStart, cancellationToken))
        {
            return null;
        }

        // The first time the bot runs there is no finished week to close, so it only notes where it started.
        var isFirstWeek = !await db.WeeklyResets.AnyAsync(cancellationToken);

        db.WeeklyResets.Add(new WeeklyReset { WeekStart = weekStart });
        await db.SaveChangesAsync(cancellationToken);

        if (isFirstWeek)
        {
            await transaction.CommitAsync(cancellationToken);
            return null;
        }

        var results = await GetResultsAsync(db, topCount, cancellationToken);

        // Clearing the allowance date lets everyone claim again today. Without it, a player who claimed
        // just before a late reset would lose those chips and have to wait until tomorrow.
        await db.Players.ExecuteUpdateAsync(set => set
            .SetProperty(p => p.Balance, 0)
            .SetProperty(p => p.LastAllowanceDate, (DateOnly?)null), cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return results;
    }

    private static async Task<IReadOnlyList<WeeklyResult>> GetResultsAsync(
        BlackjackDbContext db, int topCount, CancellationToken cancellationToken)
    {
        var servers = await db.GuildSettings
            .Where(gs => gs.LeaderboardChannelId != null)
            .ToListAsync(cancellationToken);

        var results = new List<WeeklyResult>();

        foreach (var server in servers)
        {
            // Players on 0 chips are left out, so a server where nobody played isn't sent an empty leaderboard.
            var topPlayers = await LeaderboardService.TopPlayers(db, server.GuildId, topCount).ToListAsync(cancellationToken);
            topPlayers.RemoveAll(entry => entry.Balance == 0);

            if (topPlayers.Count > 0)
            {
                results.Add(new WeeklyResult(server.GuildId, server.LeaderboardChannelId!.Value, topPlayers));
            }
        }

        return results;
    }
}
