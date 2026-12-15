namespace Blackjack.Data;

/// <summary>
/// A row in the WeeklyResets table: records that a week has been started, so its reset can't run twice,
/// and a reset missed while the bot was offline can be noticed.
/// </summary>
public sealed class WeeklyReset
{
    /// <summary>The Monday the week starts on, in the bot's configured time zone.</summary>
    public DateOnly WeekStart { get; set; }
}
