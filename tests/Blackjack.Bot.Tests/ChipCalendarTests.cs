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

    [Theory]
    [InlineData(7)] // Monday: the week started today
    [InlineData(8)] // Tuesday
    [InlineData(13)] // Sunday: still the same week
    public void CurrentWeekStart_IsTheMostRecentMonday(int day)
    {
        var calendar = CalendarAt(new DateTimeOffset(2026, 12, day, 12, 0, 0, TimeSpan.Zero), "UTC");

        Assert.Equal(new DateOnly(2026, 12, 7), calendar.CurrentWeekStart());
    }

    [Theory]
    // 2026-12-07 is a Monday, so the next reset is midnight at the start of Monday 2026-12-14.
    [InlineData(2026, 12, 8, 12)] // Tuesday midday
    [InlineData(2026, 12, 11, 9)] // Friday morning
    [InlineData(2026, 12, 13, 23)] // Sunday, an hour before the reset
    [InlineData(2026, 12, 7, 0)] // Monday at the very start: the reset that just happened doesn't count
    public void NextWeeklyReset_IsTheComingMondayMidnight(int year, int month, int day, int hourUtc)
    {
        var calendar = CalendarAt(new DateTimeOffset(year, month, day, hourUtc, 0, 0, TimeSpan.Zero), "UTC");

        Assert.Equal(new DateTimeOffset(2026, 12, 14, 0, 0, 0, TimeSpan.Zero), calendar.NextWeeklyReset());
    }

    [Fact]
    public void NextWeeklyReset_IsMidnightInTheConfiguredTimeZone()
    {
        // Sunday 13 December, 23:00 in New York (04:00 UTC on the 14th).
        var calendar = CalendarAt(new DateTimeOffset(2026, 12, 14, 4, 0, 0, TimeSpan.Zero), "America/New_York");

        // Midnight in New York in December is 05:00 UTC.
        Assert.Equal(new DateTimeOffset(2026, 12, 14, 5, 0, 0, TimeSpan.Zero), calendar.NextWeeklyReset());
    }

    [Fact]
    public void NextWeeklyReset_UsesThatDatesDaylightSavingOffset()
    {
        // Thursday 2 July 2026: New York is on summer time (UTC-4), so midnight is 04:00 UTC, not 05:00.
        var calendar = CalendarAt(new DateTimeOffset(2026, 7, 2, 12, 0, 0, TimeSpan.Zero), "America/New_York");

        Assert.Equal(new DateTimeOffset(2026, 7, 6, 4, 0, 0, TimeSpan.Zero), calendar.NextWeeklyReset());
    }

    private static ChipCalendar CalendarAt(DateTimeOffset utcNow, string timeZone) =>
        new(Options.Create(new ChipOptions { TimeZone = timeZone }), new FixedTimeProvider(utcNow));

    /// <summary>A clock that's stopped at one moment, so tests know exactly what "now" is.</summary>
    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
