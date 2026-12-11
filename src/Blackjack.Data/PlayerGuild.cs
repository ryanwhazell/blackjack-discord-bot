namespace Blackjack.Data;

/// <summary>
/// A row in the PlayerGuilds table: records that a player has used the bot in a server.
/// Balances are global, so this is how a server's leaderboard knows which players belong on it.
/// </summary>
/// <remarks>
/// Discord's API calls servers "guilds", so the code does too.
/// </remarks>
public sealed class PlayerGuild
{
    /// <summary>The player's Discord user ID. Points at their row in Players.</summary>
    public ulong DiscordUserId { get; set; }

    /// <summary>The Discord ID of the server they played in.</summary>
    public ulong GuildId { get; set; }
}
