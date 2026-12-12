using Microsoft.EntityFrameworkCore;

namespace Blackjack.Data;

/// <summary>
/// Reads and changes Discord Server settings set by the admin, so that an admin may
/// set a specific channel for weekly leaderboard display.
/// </summary>
public sealed class GuildSettingsService(IDbContextFactory<BlackjackDbContext> contextFactory)
{
    /// <summary>Retrieve Discord Settings by the ID.</summary>
    public async Task<ulong?> GetLeaderboardChannelAsync(ulong guildId, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        
        return await db.GuildSettings
            .Where(gs => gs.GuildId == guildId)
            .Select(gs => gs.LeaderboardChannelId)
            .SingleOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// Set the channel that the Weekly Leaderboard results should display in.
    /// </summary>
    public async Task SetLeaderboardChannelAsync(ulong guildId, ulong? channelId, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        await EnsureGuildSettingsExistsAsync(db, guildId, cancellationToken);

        await db.GuildSettings
            .Where(gs => gs.GuildId == guildId)
            .ExecuteUpdateAsync(set => set
                .SetProperty(gs => gs.LeaderboardChannelId, channelId), cancellationToken);
    }

    /// <summary>
    /// Determine whether or not Guild Settings exist. If they do not, create them.
    /// </summary>
    private static async Task EnsureGuildSettingsExistsAsync(BlackjackDbContext db, ulong guildId, CancellationToken cancellationToken)
    {
        if (await db.GuildSettings.AnyAsync(gs => gs.GuildId == guildId, cancellationToken))
        {
            return;
        }

        db.GuildSettings.Add(new GuildSettings { GuildId = guildId });
        await db.SaveChangesAsync(cancellationToken);
    }
}

