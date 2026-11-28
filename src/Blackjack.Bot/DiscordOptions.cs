using System.ComponentModel.DataAnnotations;

namespace Blackjack.Bot;

public sealed class DiscordOptions
{
    public const string SectionName = "Discord";

    [Required]
    // If the token is missing, the app fails at startup. 
    public string Token { get; init; } = string.Empty;

    /// <summary>
    /// Development guild for instant command registration. If 0, commands register globally.
    /// </summary>
    public ulong GuildId { get; init; }
    
}
