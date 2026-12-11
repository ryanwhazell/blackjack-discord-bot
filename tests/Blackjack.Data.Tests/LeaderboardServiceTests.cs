namespace Blackjack.Data.Tests;

// Who is on a leaderboard depends on PlayerAccountService.RecordGuildAsync, so both are tested together here.
public sealed class LeaderboardServiceTests : IDisposable
{
    private const ulong Alice = 1;
    private const ulong Bob = 2;
    private const ulong Carol = 3;
    private const ulong Dave = 4;

    private const ulong ServerA = 100;
    private const ulong ServerB = 200;

    private readonly TestDatabase _database = new();
    private readonly PlayerAccountService _accounts;
    private readonly LeaderboardService _leaderboard;

    public LeaderboardServiceTests()
    {
        _accounts = new PlayerAccountService(_database);
        _leaderboard = new LeaderboardService(_database);
    }

    public void Dispose() => _database.Dispose();

    // Sets up a player in a server with a given balance.
    private async Task AddPlayerAsync(ulong playerId, ulong guildId, int balance)
    {
        await _accounts.RecordGuildAsync(playerId, guildId);
        await _accounts.AddChipsAsync(playerId, balance);
    }

    [Fact]
    public async Task TopPlayers_HighestBalanceFirst()
    {
        await AddPlayerAsync(Alice, ServerA, 50);
        await AddPlayerAsync(Bob, ServerA, 300);
        await AddPlayerAsync(Carol, ServerA, 120);

        var top = await _leaderboard.GetTopPlayersAsync(ServerA, 5);

        Assert.Equal([Bob, Carol, Alice], top.Select(entry => entry.PlayerId));
        Assert.Equal([300, 120, 50], top.Select(entry => entry.Balance));
    }

    [Fact]
    public async Task TopPlayers_ReturnsAtMostCount()
    {
        await AddPlayerAsync(Alice, ServerA, 10);
        await AddPlayerAsync(Bob, ServerA, 20);
        await AddPlayerAsync(Carol, ServerA, 30);

        var top = await _leaderboard.GetTopPlayersAsync(ServerA, 2);

        Assert.Equal([Carol, Bob], top.Select(entry => entry.PlayerId));
    }

    [Fact]
    public async Task TopPlayers_OnlyIncludesPlayersOfThatServer()
    {
        await AddPlayerAsync(Alice, ServerA, 10);
        await AddPlayerAsync(Bob, ServerB, 999);

        var top = await _leaderboard.GetTopPlayersAsync(ServerA, 5);

        Assert.Equal([Alice], top.Select(entry => entry.PlayerId));
    }

    [Fact]
    public async Task TopPlayers_PlayerInTwoServers_AppearsOnBoth()
    {
        // Balances are global: the same chips count on every server the player has played in.
        await AddPlayerAsync(Alice, ServerA, 75);
        await _accounts.RecordGuildAsync(Alice, ServerB);

        var topA = await _leaderboard.GetTopPlayersAsync(ServerA, 5);
        var topB = await _leaderboard.GetTopPlayersAsync(ServerB, 5);

        Assert.Equal(new LeaderboardEntry(Alice, 75), Assert.Single(topA));
        Assert.Equal(new LeaderboardEntry(Alice, 75), Assert.Single(topB));
    }

    [Fact]
    public async Task TopPlayers_TiedBalances_LowerIdFirst()
    {
        await AddPlayerAsync(Dave, ServerA, 100);
        await AddPlayerAsync(Bob, ServerA, 100);

        var top = await _leaderboard.GetTopPlayersAsync(ServerA, 5);

        Assert.Equal([Bob, Dave], top.Select(entry => entry.PlayerId));
    }

    [Fact]
    public async Task TopPlayers_NoPlayersInServer_IsEmpty()
    {
        Assert.Empty(await _leaderboard.GetTopPlayersAsync(ServerA, 5));
    }

    [Fact]
    public async Task TopPlayers_CountNotPositive_Throws()
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _leaderboard.GetTopPlayersAsync(ServerA, 0));
    }

    [Fact]
    public async Task RecordGuild_SameServerTwice_ListsPlayerOnce()
    {
        // Every command records the server, so repeats must be harmless.
        await AddPlayerAsync(Alice, ServerA, 10);
        await _accounts.RecordGuildAsync(Alice, ServerA);

        var top = await _leaderboard.GetTopPlayersAsync(ServerA, 5);

        Assert.Single(top);
    }

    [Fact]
    public async Task RecordGuild_NewPlayer_CreatesThemWithZeroBalance()
    {
        await _accounts.RecordGuildAsync(Alice, ServerA);

        var top = await _leaderboard.GetTopPlayersAsync(ServerA, 5);

        Assert.Equal(new LeaderboardEntry(Alice, 0), Assert.Single(top));
    }
}
