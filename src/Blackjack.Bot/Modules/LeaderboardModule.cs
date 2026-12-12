using Blackjack.Bot.Leaderboards;
using Blackjack.Data;

using Discord;
using Discord.Interactions;

namespace Blackjack.Bot.Modules;

/// <summary>
/// The /leaderboard command: this server's top players this week.
/// </summary>
public sealed class LeaderboardModule(
    LeaderboardService leaderboard,
    GuildSettingsService guildSettings,
    PlayerCheckIn checkIn,
    ChipCalendar calendar) : InteractionModuleBase<SocketInteractionContext>
{
    /// <summary>How many players the leaderboard shows.</summary>
    public const int TopCount = 5;

    [SlashCommand("leaderboard", "See this server's top players this week")]
    // Tells Discord to offer this command only in servers, not in direct messages,
    // since a leaderboard belongs to a server.
    [CommandContextType(InteractionContextType.Guild)]
    public async Task ShowAsync()
    {
        // Discord shouldn't send this command from a DM, but checking keeps Context.Guild safe to use below.
        if (Context.Guild is null)
        {
            await RespondAsync("The leaderboard only works in a server.", ephemeral: true);
            return;
        }

        var allowanceNotice = await checkIn.CheckInAsync(Context.User.Id, Context.Guild.Id);
        var topPlayers = await leaderboard.GetTopPlayersAsync(Context.Guild.Id, TopCount);
        var channelId = await guildSettings.GetLeaderboardChannelAsync(Context.Guild.Id);

        // Public, so the whole channel can see the standings.
        await RespondAsync(
            text: allowanceNotice,
            embed: LeaderboardView.BuildEmbed(topPlayers, calendar.NextWeeklyReset(), hasChannel: channelId is not null));
    }
}
