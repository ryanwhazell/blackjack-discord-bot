namespace Blackjack.Data;

/// <summary>
/// A row in the GuildSettings table: one server's settings for the bot, such as where to announce the weekly leaderboard
/// </summary>
public sealed class GuildSettings
{
    /// <summary>The Discord ID of the server.</summary>
    public ulong GuildId { get; set; }

    /// <summary>
    /// The channel to post the weekly leaderboard results in, or null if the server hasn't chosen one
    /// (or has turned announcements off), in which case nothing is posted.
    /// </summary>
    public ulong? LeaderboardChannelId { get; set; }
}