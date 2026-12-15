using Microsoft.EntityFrameworkCore;

namespace Blackjack.Data;

/// <summary>
/// EF Core's view of the database: each DbSet is a table, and the model below describes its rules.
/// Changes to the model are turned into migrations (see the Migrations folder), which create and update the real tables.
/// </summary>
public sealed class BlackjackDbContext(DbContextOptions<BlackjackDbContext> options) : DbContext(options)
{
    public DbSet<Player> Players => Set<Player>();

    public DbSet<PlayerGuild> PlayerGuilds => Set<PlayerGuild>();

    public DbSet<GuildSettings> GuildSettings => Set<GuildSettings>();

    public DbSet<WeeklyReset> WeeklyResets => Set<WeeklyReset>();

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

        modelBuilder.Entity<PlayerGuild>(playerGuild =>
        {
            // The pair together is the key, so each player is recorded once per server.
            playerGuild.HasKey(pg => new { pg.DiscordUserId, pg.GuildId });

            // Every row must belong to a real player. Deleting a player deletes their rows here too.
            playerGuild.HasOne<Player>()
                .WithMany()
                .HasForeignKey(pg => pg.DiscordUserId)
                .OnDelete(DeleteBehavior.Cascade);

            // The leaderboard looks players up by server, so the database keeps an index on it to make that fast.
            playerGuild.HasIndex(pg => pg.GuildId);
        });

        modelBuilder.Entity<GuildSettings>(guildSettings =>
        {
            // One row per server.
            guildSettings.HasKey(gs => gs.GuildId);

            // Discord assigns the ID, so the database must not generate one.
            guildSettings.Property(gs => gs.GuildId).ValueGeneratedNever();
        });

        // One row per week, so the same week can't be reset twice.
        modelBuilder.Entity<WeeklyReset>().HasKey(reset => reset.WeekStart);
    }
}
