using Microsoft.EntityFrameworkCore;

namespace Blackjack.Data.Tests;

// xUnit creates a new instance of the test class for every test, and disposes it afterwards,
// so each test gets its own fresh, empty database.
public sealed class PlayerAccountServiceTests : IDisposable
{
    private const ulong Alice = 1;
    private const ulong Bob = 2;
    private const int Allowance = 100;

    // A fixed date rather than "now", so the tests give the same result whatever day they run.
    private static readonly DateOnly Today = new(2026, 12, 10);

    private readonly TestDatabase _database = new();
    private readonly PlayerAccountService _accounts;

    public PlayerAccountServiceTests()
    {
        _accounts = new PlayerAccountService(_database);
    }

    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task NewPlayer_HasZeroBalance()
    {
        Assert.Equal(0, await _accounts.GetBalanceAsync(Alice));
    }

    [Fact]
    public async Task AddChips_IncreasesBalance()
    {
        await _accounts.AddChipsAsync(Alice, 10);
        await _accounts.AddChipsAsync(Alice, 5);

        Assert.Equal(15, await _accounts.GetBalanceAsync(Alice));
    }

    [Fact]
    public async Task TrySpend_EnoughChips_TakesThem()
    {
        await _accounts.AddChipsAsync(Alice, 10);

        var spent = await _accounts.TrySpendChipsAsync(Alice, 4);

        Assert.True(spent);
        Assert.Equal(6, await _accounts.GetBalanceAsync(Alice));
    }

    [Fact]
    public async Task TrySpend_WholeBalance_LeavesZero()
    {
        await _accounts.AddChipsAsync(Alice, 10);

        Assert.True(await _accounts.TrySpendChipsAsync(Alice, 10));
        Assert.Equal(0, await _accounts.GetBalanceAsync(Alice));
    }

    [Fact]
    public async Task TrySpend_NotEnoughChips_ChangesNothing()
    {
        await _accounts.AddChipsAsync(Alice, 3);

        var spent = await _accounts.TrySpendChipsAsync(Alice, 5);

        Assert.False(spent);
        Assert.Equal(3, await _accounts.GetBalanceAsync(Alice));
    }

    [Fact]
    public async Task TrySpend_UnknownPlayer_ReturnsFalse()
    {
        Assert.False(await _accounts.TrySpendChipsAsync(Alice, 1));
    }

    [Fact]
    public async Task PlayersBalancesAreSeparate()
    {
        await _accounts.AddChipsAsync(Alice, 10);
        await _accounts.AddChipsAsync(Bob, 3);

        await _accounts.TrySpendChipsAsync(Alice, 4);

        Assert.Equal(6, await _accounts.GetBalanceAsync(Alice));
        Assert.Equal(3, await _accounts.GetBalanceAsync(Bob));
    }

    [Fact]
    public async Task RealDiscordSizedId_IsStoredCorrectly()
    {
        // Discord IDs are 18-19 digits long, far beyond the range of an int.
        const ulong discordId = 1_234_567_890_123_456_789;

        await _accounts.AddChipsAsync(discordId, 7);

        Assert.Equal(7, await _accounts.GetBalanceAsync(discordId));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task NonPositiveAmounts_Throw(int amount)
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _accounts.AddChipsAsync(Alice, amount));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _accounts.TrySpendChipsAsync(Alice, amount));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _accounts.TryClaimDailyAllowanceAsync(Alice, Today, amount));
    }

    [Fact]
    public async Task ClaimAllowance_NewPlayer_GetsChips()
    {
        var claimed = await _accounts.TryClaimDailyAllowanceAsync(Alice, Today, Allowance);

        Assert.True(claimed);
        Assert.Equal(Allowance, await _accounts.GetBalanceAsync(Alice));
    }

    [Fact]
    public async Task ClaimAllowance_TwiceSameDay_OnlyPaysOnce()
    {
        await _accounts.TryClaimDailyAllowanceAsync(Alice, Today, Allowance);

        var claimedAgain = await _accounts.TryClaimDailyAllowanceAsync(Alice, Today, Allowance);

        Assert.False(claimedAgain);
        Assert.Equal(Allowance, await _accounts.GetBalanceAsync(Alice));
    }

    [Fact]
    public async Task ClaimAllowance_NextDay_PaysAgain()
    {
        await _accounts.TryClaimDailyAllowanceAsync(Alice, Today, Allowance);

        var claimedTomorrow = await _accounts.TryClaimDailyAllowanceAsync(Alice, Today.AddDays(1), Allowance);

        Assert.True(claimedTomorrow);
        Assert.Equal(Allowance * 2, await _accounts.GetBalanceAsync(Alice));
    }

    [Fact]
    public async Task ClaimAllowance_AddsToExistingBalance()
    {
        await _accounts.AddChipsAsync(Alice, 50);

        await _accounts.TryClaimDailyAllowanceAsync(Alice, Today, Allowance);

        Assert.Equal(50 + Allowance, await _accounts.GetBalanceAsync(Alice));
    }

    [Fact]
    public async Task ClaimAllowance_IsTrackedPerPlayer()
    {
        await _accounts.TryClaimDailyAllowanceAsync(Alice, Today, Allowance);

        var bobClaimed = await _accounts.TryClaimDailyAllowanceAsync(Bob, Today, Allowance);

        Assert.True(bobClaimed);
        Assert.Equal(Allowance, await _accounts.GetBalanceAsync(Bob));
    }

    [Fact]
    public async Task Database_RejectsNegativeBalance()
    {
        // Bypasses the service on purpose, to prove the database's own rule holds even if code is wrong.
        await using var db = _database.CreateDbContext();
        db.Players.Add(new Player { DiscordUserId = Alice, Balance = -1 });

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}
