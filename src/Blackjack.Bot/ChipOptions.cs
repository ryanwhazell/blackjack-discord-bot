using System.ComponentModel.DataAnnotations;

namespace Blackjack.Bot;

/// <summary>
/// Chip settings, read from the "Chips" section of configuration (appsettings.json).
/// </summary>
public sealed class ChipOptions
{
    public const string SectionName = "Chips";

    /// <summary>Chips a player receives once per day, the first time they use a command.</summary>
    [Range(1, int.MaxValue)]
    public int DailyAllowance { get; init; } = 100;

    /// <summary>
    /// The IANA time zone ID (for example "America/New_York") that decides when a new day starts.
    /// Checked at startup in Program.cs, so a typo stops the bot rather than silently using the wrong zone.
    /// </summary>
    [Required]
    public string TimeZone { get; init; } = "UTC";
}
