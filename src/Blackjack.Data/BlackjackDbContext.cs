using Microsoft.EntityFrameworkCore;

namespace Blackjack.Data;

/// <summary>
/// EF Core's view of the database: each DbSet is a table, and the model below describes its rules.
/// Changes to the model are turned into migrations (see the Migrations folder), which create and update the real tables.
/// </summary>
public sealed class BlackjackDbContext(DbContextOptions<BlackjackDbContext> options) : DbContext(options)
{
    public DbSet<Player> Players => Set<Player>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Player>(player =>
        {
            player.HasKey(p => p.DiscordUserId);

            // Discord assigns the ID, so the database must not generate one.
            player.Property(p => p.DiscordUserId).ValueGeneratedNever();

            // A rule in the database itself: even buggy code can't save a negative balance.
            player.ToTable(table => table.HasCheckConstraint("CK_Players_Balance_NotNegative", "\"Balance\" >= 0"));
        });
    }
}
