using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Blackjack.Data.Tests;

/// <summary>
/// A real SQLite database that lives in memory for the length of one test.
/// It is built by running the project's actual migrations, so the tests check those too.
/// </summary>
public sealed class TestDatabase : IDbContextFactory<BlackjackDbContext>, IDisposable
{
    // An in-memory SQLite database exists only while a connection to it is open,
    // so one connection is held open for the whole test and shared by every DbContext.
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly DbContextOptions<BlackjackDbContext> _options;

    public TestDatabase()
    {
        _connection.Open();
        _options = new DbContextOptionsBuilder<BlackjackDbContext>()
            .UseSqlite(_connection)
            .Options;

        using var db = CreateDbContext();
        db.Database.Migrate();
    }

    public BlackjackDbContext CreateDbContext() => new(_options);

    public void Dispose() => _connection.Dispose();
}
