using Blackjack.Data;

using Discord;

namespace Blackjack.Bot.Leaderboards;

/// <summary>
/// Turns a server's top players into the embed Discord shows. Only formats; the ranking comes from LeaderboardService.
/// </summary>
public static class LeaderboardView
{
    private static readonly string[] Medals = ["🥇", "🥈", "🥉"];

    public static Embed BuildEmbed(IReadOnlyList<LeaderboardEntry> topPlayers, DateTimeOffset nextReset)
    {
        var standings = topPlayers.Count == 0
            ? "No one has played in this server yet. Start with `/blackjack`!"
            : string.Join("\n", topPlayers.Select(FormatLine));

        return new EmbedBuilder()
            .WithTitle("🏆 Weekly Leaderboard")
            .WithDescription(standings)
            .AddField("Resets", $"{DiscordTimestamp(nextReset, 'F')} ({DiscordTimestamp(nextReset, 'R')})")
            .WithColor(Color.Gold)
            .Build();
    }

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
