using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Blackjack.Data;

public static class DatabaseStartup
{
    /// <summary>
    /// Brings the database up to date by applying any migrations it hasn't had yet,
    /// creating the database file first if it doesn't exist.
    /// </summary>
    /// <remarks>
    /// Call this once at startup, before the app starts handling requests, so no code
    /// ever runs against tables that don't exist yet. Running it again is safe: migrations
    /// that are already applied are skipped.
    /// </remarks>
    public static async Task MigrateBlackjackDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var contextFactory = services.GetRequiredService<IDbContextFactory<BlackjackDbContext>>();
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        await db.Database.MigrateAsync(cancellationToken);
    }
}
