namespace Blackjack.Data.Tests;

public sealed class WeeklyResetServiceTests : IDisposable
{
    private const ulong Alice = 1;
    private const ulong Bob = 2;

    private const ulong ServerA = 100;
    private const ulong ServerB = 200;

    private const ulong ChannelA = 1000;
    private const ulong ChannelB = 2000;

    // Both Mondays.
    private static readonly DateOnly LastWeek = new(2026, 12, 7);
    private static readonly DateOnly ThisWeek = new(2026, 12, 14);

    private readonly TestDatabase _database = new();
    private readonly PlayerAccountService _accounts;
    private readonly GuildSettingsService _guildSettings;
    private readonly WeeklyResetService _weeklyReset;

    public WeeklyResetServiceTests()
    {
        _accounts = new PlayerAccountService(_database);
        _guildSettings = new GuildSettingsService(_database);
        _weeklyReset = new WeeklyResetService(_database);
    }

    public void Dispose() => _database.Dispose();

    private async Task AddPlayerAsync(ulong playerId, ulong guildId, int balance)
    {
        await _accounts.RecordGuildAsync(playerId, guildId);
        await _accounts.AddChipsAsync(playerId, balance);
    }

    [Fact]
    public async Task TryReset_FirstEverRun_KeepsBalances()
    {
        await AddPlayerAsync(Alice, ServerA, 50);

        var results = await _weeklyReset.TryResetAsync(LastWeek, 5);

        Assert.Null(results);
        Assert.Equal(50, await _accounts.GetBalanceAsync(Alice));
    }

    [Fact]
    public async Task TryReset_SameWeekAgain_KeepsBalances()
    {
        await _weeklyReset.TryResetAsync(LastWeek, 5);
        await AddPlayerAsync(Alice, ServerA, 50);

        var results = await _weeklyReset.TryResetAsync(LastWeek, 5);

        Assert.Null(results);
        Assert.Equal(50, await _accounts.GetBalanceAsync(Alice));
    }

    [Fact]
    public async Task TryReset_NewWeek_ReturnsStandingsAndWipesBalances()
    {
        await _weeklyReset.TryResetAsync(LastWeek, 5);
        await _guildSettings.SetLeaderboardChannelAsync(ServerA, ChannelA);
        await AddPlayerAsync(Alice, ServerA, 50);
        await AddPlayerAsync(Bob, ServerA, 300);

        var results = await _weeklyReset.TryResetAsync(ThisWeek, 5);

        var result = Assert.Single(results!);
        Assert.Equal(ServerA, result.GuildId);
        Assert.Equal(ChannelA, result.ChannelId);
        Assert.Equal([new LeaderboardEntry(Bob, 300), new LeaderboardEntry(Alice, 50)], result.TopPlayers);

        Assert.Equal(0, await _accounts.GetBalanceAsync(Alice));
        Assert.Equal(0, await _accounts.GetBalanceAsync(Bob));
    }

    [Fact]
    public async Task TryReset_SeveralWeeksMissed_ResetsOnce()
    {
        // The bot was offline for three weeks.
        await _weeklyReset.TryResetAsync(ThisWeek.AddDays(-21), 5);
        await _guildSettings.SetLeaderboardChannelAsync(ServerA, ChannelA);
        await AddPlayerAsync(Alice, ServerA, 50);

        Assert.Single((await _weeklyReset.TryResetAsync(ThisWeek, 5))!);
        Assert.Null(await _weeklyReset.TryResetAsync(ThisWeek, 5));
    }

    [Fact]
    public async Task TryReset_NoChannelChosen_WipesWithoutResults()
    {
        await _weeklyReset.TryResetAsync(LastWeek, 5);
        await AddPlayerAsync(Alice, ServerA, 50);

        var results = await _weeklyReset.TryResetAsync(ThisWeek, 5);

        Assert.Empty(results!);
        Assert.Equal(0, await _accounts.GetBalanceAsync(Alice));
    }

    [Fact]
    public async Task TryReset_ServerWhereNobodyHasChips_IsLeftOut()
    {
        await _weeklyReset.TryResetAsync(LastWeek, 5);
        await _guildSettings.SetLeaderboardChannelAsync(ServerA, ChannelA);
        await _guildSettings.SetLeaderboardChannelAsync(ServerB, ChannelB);
        await AddPlayerAsync(Alice, ServerA, 50);
        await _accounts.RecordGuildAsync(Bob, ServerB);

        var results = await _weeklyReset.TryResetAsync(ThisWeek, 5);

        Assert.Equal(ServerA, Assert.Single(results!).GuildId);
    }

    [Fact]
    public async Task TryReset_AllowanceAlreadyClaimedToday_CanBeClaimedAgain()
    {
        // The bot came back online on Monday, and Alice claimed before the late reset ran.
        await _weeklyReset.TryResetAsync(LastWeek, 5);
        await _accounts.TryClaimDailyAllowanceAsync(Alice, ThisWeek, 100);

        await _weeklyReset.TryResetAsync(ThisWeek, 5);

        Assert.True(await _accounts.TryClaimDailyAllowanceAsync(Alice, ThisWeek, 100));
        Assert.Equal(100, await _accounts.GetBalanceAsync(Alice));
    }
}
