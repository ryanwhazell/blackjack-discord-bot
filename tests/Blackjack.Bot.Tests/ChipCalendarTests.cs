using Microsoft.Extensions.Options;

namespace Blackjack.Bot.Tests;

public sealed class ChipCalendarTests
{
    // 03:00 UTC on 11 December. In New York (UTC-5) it's still 22:00 on the 10th;
    // in Tokyo (UTC+9) it's already midday on the 11th.
    private static readonly DateTimeOffset EarlyMorningUtc = new(2026, 12, 11, 3, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("UTC", 11)]
    [InlineData("America/New_York", 10)]
    [InlineData("Asia/Tokyo", 11)]
    public void Today_UsesTheConfiguredTimeZone(string timeZone, int expectedDay)
    {
        var calendar = CalendarAt(EarlyMorningUtc, timeZone);

        Assert.Equal(new DateOnly(2026, 12, expectedDay), calendar.Today());
    }

    [Fact]
    public void Today_ChangesAtLocalMidnight()
    {
        // Midnight in New York is 05:00 UTC in December.
        var justBefore = CalendarAt(new DateTimeOffset(2026, 12, 11, 4, 59, 59, TimeSpan.Zero), "America/New_York");
        var justAfter = CalendarAt(new DateTimeOffset(2026, 12, 11, 5, 0, 0, TimeSpan.Zero), "America/New_York");

        Assert.Equal(new DateOnly(2026, 12, 10), justBefore.Today());
        Assert.Equal(new DateOnly(2026, 12, 11), justAfter.Today());
    }

    private static ChipCalendar CalendarAt(DateTimeOffset utcNow, string timeZone) =>
        new(Options.Create(new ChipOptions { TimeZone = timeZone }), new FixedTimeProvider(utcNow));

    /// <summary>A clock that's stopped at one moment, so tests know exactly what "now" is.</summary>
    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
