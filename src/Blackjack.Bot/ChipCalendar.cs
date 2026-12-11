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

    /// <summary>
    /// The week ends at midnight at the end of Sunday, so each week runs Monday to Sunday.
    /// </summary>
    public const DayOfWeek FirstDayOfWeek = DayOfWeek.Monday;

    /// <summary>Today's date in the configured time zone.</summary>
    public DateOnly Today()
    {
        var now = TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), _timeZone);

        return DateOnly.FromDateTime(now.DateTime);
    }

    /// <summary>
    /// The next weekly reset: the coming midnight between Sunday and Monday, in the configured time zone.
    /// </summary>
    /// <remarks>
    /// On a Monday the reset has just happened, at the start of the day, so the next one is a week away.
    /// </remarks>
    public DateTimeOffset NextWeeklyReset()
    {
        var today = Today();

        // How many days until the next Monday: 1 on a Sunday, 6 on a Tuesday, and 0 on a Monday itself.
        // The "+ 7" keeps the result from going negative before the "% 7" wraps it into 0-6.
        var daysUntil = ((int)FirstDayOfWeek - (int)today.DayOfWeek + 7) % 7;
        if (daysUntil == 0)
        {
            daysUntil = 7;
        }

        var localMidnight = today.AddDays(daysUntil).ToDateTime(TimeOnly.MinValue);

        // The same clock time can be a different UTC moment depending on the date
        // (New York is UTC-5 in winter, UTC-4 in summer), so the offset is looked up for that date.
        return new DateTimeOffset(localMidnight, _timeZone.GetUtcOffset(localMidnight));
    }
}
