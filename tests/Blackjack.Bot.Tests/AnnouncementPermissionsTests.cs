using Blackjack.Bot.Leaderboards;

using Discord;

namespace Blackjack.Bot.Tests;

public sealed class AnnouncementPermissionsTests
{
    [Fact]
    public void FindMissing_EverythingAllowed_ReturnsNothing()
    {
        var permissions = new GuildPermissions(viewChannel: true, sendMessages: true, embedLinks: true);

        Assert.Empty(AnnouncementPermissions.FindMissing(permissions));
    }

    [Fact]
    public void FindMissing_OneNotAllowed_ReturnsOnlyThatOne()
    {
        var permissions = new GuildPermissions(viewChannel: true, sendMessages: true, embedLinks: false);

        Assert.Equal(["Embed Links"], AnnouncementPermissions.FindMissing(permissions));
    }

    [Fact]
    public void FindMissing_NothingAllowed_ReturnsAllThree()
    {
        Assert.Equal(
            ["View Channel", "Send Messages", "Embed Links"],
            AnnouncementPermissions.FindMissing(GuildPermissions.None));
    }
}
