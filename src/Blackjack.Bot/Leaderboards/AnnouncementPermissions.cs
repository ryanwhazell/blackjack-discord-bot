using Discord;

namespace Blackjack.Bot.Leaderboards;

/// <summary>
/// What the bot must be allowed to do in a channel before it can announce the weekly leaderboard there.
/// </summary>
public static class AnnouncementPermissions
{
    /// <summary>
    /// The permissions the bot still needs, named as they appear in Discord's settings so an admin can find them.
    /// Empty if the bot is ready to post. (Discord.Net uses its GuildPermissions type for a command's permissions,
    /// but the values are the ones that apply in the channel it was run in.)
    /// </summary>
    public static IReadOnlyList<string> FindMissing(GuildPermissions permissions)
    {
        var missing = new List<string>();

        if (!permissions.ViewChannel)
        {
            missing.Add("View Channel");
        }

        if (!permissions.SendMessages)
        {
            missing.Add("Send Messages");
        }

        // The leaderboard is an embed, which Discord leaves out of the message without this.
        if (!permissions.EmbedLinks)
        {
            missing.Add("Embed Links");
        }

        return missing;
    }
}
