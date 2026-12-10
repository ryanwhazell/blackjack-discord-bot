using Blackjack.Core;

namespace Blackjack.Bot.Games;

/// <summary>
/// A round in progress, tied to the Discord user who started it.
/// </summary>
/// <param name="Id">
/// Unique per game. It is put into each button's custom ID, so a click can be matched
/// to the exact game it was shown for, and buttons on an older message do nothing.
/// </param>
/// <param name="PlayerId">The Discord user ID of the player.</param>
/// <param name="Round">The core game logic for this round.</param>
public sealed record ActiveGame(Guid Id, ulong PlayerId, Round Round);
