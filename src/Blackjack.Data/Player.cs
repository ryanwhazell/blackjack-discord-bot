namespace Blackjack.Data;

/// <summary>
/// A row in the Players table: one per Discord user who has used the bot.
/// </summary>
public sealed class Player
{
    /// <summary>The user's Discord ID. Discord IDs are unique, so this is the primary key.</summary>
    public ulong DiscordUserId { get; set; }

    /// <summary>Chips the player currently holds. The database refuses negative values.</summary>
    public int Balance { get; set; }

    /// <summary>The last date a player received their daily allowance of chips.</summary>
    public DateOnly? LastAllowanceDate { get; set; }
}
