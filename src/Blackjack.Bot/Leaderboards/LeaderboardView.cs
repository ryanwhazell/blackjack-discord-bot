using Blackjack.Data;

using Discord;

namespace Blackjack.Bot.Leaderboards;

/// <summary>
/// Turns a server's top players into the embed Discord shows. Only formats; the ranking comes from LeaderboardService.
/// </summary>
public static class LeaderboardView
{
    /// <summary>How many players a leaderboard shows.</summary>
    public const int TopCount = 5;

    private static readonly string[] Medals = ["🥇", "🥈", "🥉"];

    /// <param name="hasChannel">
    /// Whether the server has chosen a channel for the weekly results. If not, a hint tells admins how to.
    /// </param>
    public static Embed BuildEmbed(
        IReadOnlyList<LeaderboardEntry> topPlayers,
        DateTimeOffset nextReset,
        bool hasChannel)
    {
        var standings = topPlayers.Count == 0
            ? "No one has played in this server yet. Start with `/blackjack`!"
            : FormatLines(topPlayers);

        var embed = new EmbedBuilder()
            .WithTitle("🏆 Weekly Leaderboard")
            .WithDescription(standings)
            .AddField("Resets", $"{DiscordTimestamp(nextReset, 'F')} ({DiscordTimestamp(nextReset, 'R')})")
            .WithColor(Color.Gold);

        if (!hasChannel)
        {
            embed.WithFooter("Admins: run /blackjack-leaderboard-channel in a channel to post the weekly results there.");
        }

        return embed.Build();
    }

    /// <summary>The final standings, posted to a server's chosen channel after the weekly reset.</summary>
    public static Embed BuildResultsEmbed(IReadOnlyList<LeaderboardEntry> topPlayers)
    {
        return new EmbedBuilder()
            .WithTitle("🏆 Last Week's Final Results")
            .WithDescription(FormatLines(topPlayers))
            .AddField("A new week has started", "All balances are back to zero. Use `/blackjack` to get today's chips and play!")
            .WithColor(Color.Gold)
            .Build();
    }

    private static string FormatLines(IReadOnlyList<LeaderboardEntry> topPlayers) =>
        string.Join("\n", topPlayers.Select(FormatLine));

    private static string FormatLine(LeaderboardEntry entry, int index)
    {
        var place = index < Medals.Length ? Medals[index] : $"**{index + 1}.**";

        // <@id> shows as the player's name. Inside an embed it never pings them.
        return $"{place} <@{entry.PlayerId}>: **{entry.Balance}** chips";
    }

    /// <summary>
    /// Discord's timestamp markup. Each reader's app shows it in their own time zone and language:
    /// style 'F' is a full date and time, 'R' is relative ("in 3 days") and counts down by itself.
    /// </summary>
    private static string DiscordTimestamp(DateTimeOffset moment, char style) =>
        $"<t:{moment.ToUnixTimeSeconds()}:{style}>";
}
