using Blackjack.Data;

using Microsoft.Extensions.Options;

namespace Blackjack.Bot;

/// <summary>
/// What happens at the start of every slash command, whichever module it's in:
/// the player gets their daily allowance, and the server is recorded for its leaderboard.
/// </summary>
public sealed class PlayerCheckIn(
    PlayerAccountService playerAccount,
    ChipCalendar calendar,
    IOptions<ChipOptions> chipOptions)
{
    /// <param name="guildId">The server the command was used in, or null in a direct message.</param>
    /// <returns>A message to show the player if they received their allowance; otherwise null.</returns>
    public async Task<string?> CheckInAsync(ulong playerId, ulong? guildId)
    {
        var amount = chipOptions.Value.DailyAllowance;
        var claimed = await playerAccount.TryClaimDailyAllowanceAsync(playerId, calendar.Today(), amount);

        // Direct messages aren't part of any server, so there's no leaderboard to join.
        if (guildId is { } id)
        {
            await playerAccount.RecordGuildAsync(playerId, id);
        }

        return claimed ? $"🎁 You received your daily **{amount}** chips!" : null;
    }
}
