using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Blackjack.Data;

public static class DataServiceCollectionExtensions
{
    /// <summary>
    /// Registers the database, <see cref="PlayerAccountService"/>, <see cref="LeaderboardService"/>, and 
    /// <see cref="GuildSettingsService"/> so the host only needs one line and a connection string, and doesn't 
    /// have to know how the data layer is built.
    /// </summary>
    public static IServiceCollection AddBlackjackData(this IServiceCollection services, string connectionString)
    {
        services.AddDbContextFactory<BlackjackDbContext>(options => options.UseSqlite(connectionString));
        services.AddSingleton<PlayerAccountService>();
        services.AddSingleton<LeaderboardService>();
        services.AddSingleton<GuildSettingsService>();

        return services;
    }
}
