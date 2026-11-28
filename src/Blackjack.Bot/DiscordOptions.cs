using System.ComponentModel.DataAnnotations;

namespace Blackjack.Bot;

public sealed class DiscordOptions
{
    public const string SectionName = "Discord";

    [Required]
    // If the token is missing, the app fails at startup. 
    public string Token { get; init; } = string.Empty;
}
