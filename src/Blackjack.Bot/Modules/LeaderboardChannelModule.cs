using Blackjack.Bot.Leaderboards;
using Blackjack.Data;

using Discord;
using Discord.Interactions;

namespace Blackjack.Bot.Modules;

/// <summary>
/// The /blackjack-leaderboard-channel command: a server admin chooses where the weekly results are posted.
/// </summary>
public sealed class LeaderboardChannelModule(
    GuildSettingsService guildSettings) : InteractionModuleBase<SocketInteractionContext>
{
    [SlashCommand("blackjack-leaderboard-channel", "Post the weekly leaderboard results in this channel")]
    [CommandContextType(InteractionContextType.Guild)]
    // Discord hides the command from members without Manage Server. A server's admins can
    // change who sees it under Server Settings > Integrations.
    [DefaultMemberPermissions(GuildPermission.ManageGuild)]
    public async Task SetAsync(
        [Summary(description: "Choose True to stop posting the weekly results")] bool off = false)
    {
        // Every reply is ephemeral: only the admin who ran the command needs to see it.
        if (Context.Guild is null || Context.Interaction.ChannelId is not { } channelId)
        {
            await RespondAsync("This command only works in a server.", ephemeral: true);
            return;
        }

        if (off)
        {
            await guildSettings.SetLeaderboardChannelAsync(Context.Guild.Id, null);
            await RespondAsync("Weekly leaderboard results are now off for this server.", ephemeral: true);
            return;
        }

        // Replying to a command works even where the bot can't post by itself, so a successful reply
        // proves nothing. Checking now tells the admin, instead of the weekly post failing later.
        var missing = AnnouncementPermissions.FindMissing(Context.Interaction.Permissions);
        if (missing.Count > 0)
        {
            await RespondAsync(
                $"I can't post in <#{channelId}> yet. Give me these permissions here, then try again: "
                + $"**{string.Join(", ", missing)}**.",
                ephemeral: true);
            return;
        }

        // Discord archives quiet threads, and posting in them needs a different permission.
        if (Context.Channel is IThreadChannel)
        {
            await RespondAsync("Please run this in a regular channel, not a thread.", ephemeral: true);
            return;
        }

        await guildSettings.SetLeaderboardChannelAsync(Context.Guild.Id, channelId);
        await RespondAsync($"Weekly leaderboard results will be posted in <#{channelId}>.", ephemeral: true);
    }
}
