using Microsoft.EntityFrameworkCore;

namespace Blackjack.Data;

/// <summary>
/// Reads and changes players' chip balances. The rest of the app goes through this class
/// rather than using the database directly, so the balance rules live in one place.
/// </summary>
/// <remarks>
/// Each method opens its own short-lived <see cref="BlackjackDbContext"/> from the factory.
/// A DbContext isn't safe to share between requests that run at the same time, but this service
/// is, so the bot can register it as a singleton.
/// </remarks>
public sealed class PlayerAccountService(IDbContextFactory<BlackjackDbContext> contextFactory)
{
    /// <summary>The player's balance, or 0 for someone who has never played.</summary>
    public async Task<int> GetBalanceAsync(ulong playerId, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        return await db.Players
            .Where(p => p.DiscordUserId == playerId)
            .Select(p => p.Balance)
            .SingleOrDefaultAsync(cancellationToken);
    }

    /// <summary>Adds chips to the player's balance, creating their row the first time.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="amount"/> is zero or negative.</exception>
    public async Task AddChipsAsync(ulong playerId, int amount, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        await EnsurePlayerExistsAsync(db, playerId, cancellationToken);

        // Runs as a single UPDATE in the database ("Balance = Balance + amount"), rather than
        // reading the balance, adding in C#, and saving it back. Two payouts at the same moment
        // therefore can't overwrite each other.
        await db.Players
            .Where(p => p.DiscordUserId == playerId)
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.Balance, p => p.Balance + amount), cancellationToken);
    }

    /// <summary>
    /// Takes chips from the player's balance if they have enough.
    /// </summary>
    /// <returns>True if the chips were taken; false if the balance was too low, in which case nothing changes.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="amount"/> is zero or negative.</exception>
    public async Task<bool> TrySpendChipsAsync(ulong playerId, int amount, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        // The balance check and the subtraction happen in one UPDATE statement:
        // "only if Balance >= amount". If two bets arrive at once, the second sees the already-reduced
        // balance, so a player can never spend the same chips twice.
        var rowsUpdated = await db.Players
            .Where(p => p.DiscordUserId == playerId && p.Balance >= amount)
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.Balance, p => p.Balance - amount), cancellationToken);

        return rowsUpdated == 1;
    }

    /// <summary>
    /// Gives the player their daily allowance, unless they've already had it today.
    /// Creates the player's row the first time.
    /// </summary>
    /// <param name="today">
    /// Today's date in the bot's configured time zone. The caller works this out, so this class
    /// doesn't need to know about time zones, and tests can pass any date they like.
    /// </param>
    /// <returns>True if the chips were given; false if the player had already claimed today.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="amount"/> is zero or negative.</exception>
    public async Task<bool> TryClaimDailyAllowanceAsync(ulong playerId, DateOnly today, int amount, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        await EnsurePlayerExistsAsync(db, playerId, cancellationToken);

        // Like TrySpendChipsAsync, the check ("not claimed today yet") and the change happen in one
        // UPDATE statement. If two commands arrive at the same moment, the first sets the date to today,
        // so the second no longer matches and updates nothing: the allowance can't be paid twice.
        var rowsUpdated = await db.Players
            .Where(p => p.DiscordUserId == playerId
                && (p.LastAllowanceDate == null || p.LastAllowanceDate < today))
            .ExecuteUpdateAsync(set => set
                .SetProperty(p => p.Balance, p => p.Balance + amount)
                .SetProperty(p => p.LastAllowanceDate, today), cancellationToken);

        return rowsUpdated == 1;
    }

    /// <summary>
    /// Records that the player has used the bot in this server, so they appear on its leaderboard.
    /// Safe to call on every command: a player already recorded for the server is left as they are.
    /// </summary>
    public async Task RecordGuildAsync(ulong playerId, ulong guildId, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        await EnsurePlayerExistsAsync(db, playerId, cancellationToken);

        if (await db.PlayerGuilds.AnyAsync(pg => pg.DiscordUserId == playerId && pg.GuildId == guildId, cancellationToken))
        {
            return;
        }

        db.PlayerGuilds.Add(new PlayerGuild { DiscordUserId = playerId, GuildId = guildId });

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Another command from this player recorded the same server between our check and our insert.
            // The row exists either way, which is all we need.
        }
    }

    private static async Task EnsurePlayerExistsAsync(BlackjackDbContext db, ulong playerId, CancellationToken cancellationToken)
    {
        if (await db.Players.AnyAsync(p => p.DiscordUserId == playerId, cancellationToken))
        {
            return;
        }

        db.Players.Add(new Player { DiscordUserId = playerId });

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Another request created this player between our check and our insert.
            // The row exists either way, which is all we need.
            db.ChangeTracker.Clear();
        }
    }
}
