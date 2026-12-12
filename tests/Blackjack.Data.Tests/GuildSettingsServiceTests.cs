namespace Blackjack.Data.Tests;

public sealed class GuildSettingsServiceTests : IDisposable
{
    private const ulong ServerA = 100;
    private const ulong ServerB = 200;

    private const ulong CasinoChannel = 1000;
    private const ulong LobbyChannel = 2000;

    private readonly TestDatabase _database = new();
    private readonly GuildSettingsService _guildSettings;

    public GuildSettingsServiceTests()
    {
        _guildSettings = new GuildSettingsService(_database);
    }

    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task GetLeaderboardChannel_NoChannelSet_ReturnsNull()
    {
        var channel = await _guildSettings.GetLeaderboardChannelAsync(ServerA);

        Assert.Null(channel);
    }

    [Fact]
    public async Task SetLeaderboardChannel_NewServer_SavesIt()
    {
        // The server has no settings row yet, so this has to create one. (This is the case the
        // missing SaveChangesAsync broke: the row was never written, so nothing was saved.)
        await _guildSettings.SetLeaderboardChannelAsync(ServerA, CasinoChannel);

        Assert.Equal(CasinoChannel, await _guildSettings.GetLeaderboardChannelAsync(ServerA));
    }

    [Fact]
    public async Task SetLeaderboardChannel_Again_ReplacesTheOldChannel()
    {
        await _guildSettings.SetLeaderboardChannelAsync(ServerA, CasinoChannel);

        // This time the row already exists, so it's updated rather than created.
        await _guildSettings.SetLeaderboardChannelAsync(ServerA, LobbyChannel);

        Assert.Equal(LobbyChannel, await _guildSettings.GetLeaderboardChannelAsync(ServerA));
    }

    [Fact]
    public async Task SetLeaderboardChannel_Null_TurnsAnnouncementsOff()
    {
        await _guildSettings.SetLeaderboardChannelAsync(ServerA, CasinoChannel);

        await _guildSettings.SetLeaderboardChannelAsync(ServerA, null);

        Assert.Null(await _guildSettings.GetLeaderboardChannelAsync(ServerA));
    }

    [Fact]
    public async Task SetLeaderboardChannel_EachServerKeepsItsOwn()
    {
        await _guildSettings.SetLeaderboardChannelAsync(ServerA, CasinoChannel);
        await _guildSettings.SetLeaderboardChannelAsync(ServerB, LobbyChannel);

        Assert.Equal(CasinoChannel, await _guildSettings.GetLeaderboardChannelAsync(ServerA));
        Assert.Equal(LobbyChannel, await _guildSettings.GetLeaderboardChannelAsync(ServerB));
    }
}
