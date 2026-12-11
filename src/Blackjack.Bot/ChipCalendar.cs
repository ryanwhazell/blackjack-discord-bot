using Microsoft.Extensions.Options;

namespace Blackjack.Bot;

/// <summary>
/// Works out dates in the bot's configured time zone, such as which day it is for the daily allowance.
/// </summary>
/// <remarks>
/// The current time comes from <see cref="TimeProvider"/> rather than <see cref="DateTime.Now"/>,
/// so tests can pretend it's any moment they like.
/// </remarks>
public sealed class ChipCalendar(IOptions<ChipOptions> options, TimeProvider timeProvider)
{
    private readonly TimeZoneInfo _timeZone = TimeZoneInfo.FindSystemTimeZoneById(options.Value.TimeZone);

    /// <summary>Today's date in the configured time zone.</summary>
    public DateOnly Today()
    {
        var now = TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), _timeZone);

        return DateOnly.FromDateTime(now.DateTime);
    }
}
