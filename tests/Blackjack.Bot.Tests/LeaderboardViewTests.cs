using Blackjack.Bot.Leaderboards;
using Blackjack.Data;

namespace Blackjack.Bot.Tests;

public sealed class LeaderboardViewTests
{
    private static readonly DateTimeOffset NextReset = new(2026, 12, 14, 5, 0, 0, TimeSpan.Zero);

    [Fact]
    public void BuildEmbed_NoChannelChosen_TellsAdminsAboutTheCommand()
    {
        var embed = LeaderboardView.BuildEmbed([], NextReset, hasChannel: false);

        Assert.Contains("/blackjack-leaderboard-channel", embed.Footer?.Text);
    }

    [Fact]
    public void BuildEmbed_ChannelChosen_ShowsNoHint()
    {
        var embed = LeaderboardView.BuildEmbed([], NextReset, hasChannel: true);

        Assert.Null(embed.Footer);
    }

    [Fact]
    public void BuildResultsEmbed_ListsPlayersInOrder()
    {
        var embed = LeaderboardView.BuildResultsEmbed([new LeaderboardEntry(2, 300), new LeaderboardEntry(1, 50)]);

        Assert.Equal("🥇 <@2>: **300** chips\n🥈 <@1>: **50** chips", embed.Description);
    }
}
