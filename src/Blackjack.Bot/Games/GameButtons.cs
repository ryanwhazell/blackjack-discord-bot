namespace Blackjack.Bot.Games;

/// <summary>
/// Custom ID prefixes for the game's buttons. A button's full custom ID is
/// "{prefix}:{game ID}", for example "bj-hit:3f2b...". The module's handlers match on the prefix
/// and receive the game ID as a parameter.
/// </summary>
public static class GameButtons
{
    public const string Hit = "bj-hit";
    public const string Stand = "bj-stand";
    public const string DoubleDown = "bj-double";

    public static string IdFor(string prefix, Guid gameId) => $"{prefix}:{gameId:N}";
}
