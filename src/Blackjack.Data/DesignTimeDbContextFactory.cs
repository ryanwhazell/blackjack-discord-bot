using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Blackjack.Data;

/// <summary>
/// Used only by the `dotnet ef` command-line tool, so migrations can be created from this project
/// without starting the bot. The bot configures its own connection string at runtime.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<BlackjackDbContext>
{
    public BlackjackDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<BlackjackDbContext>()
            .UseSqlite("Data Source=blackjack.db")
            .Options;

        return new BlackjackDbContext(options);
    }
}
