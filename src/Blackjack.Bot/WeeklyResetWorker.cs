using Blackjack.Bot.Games;
using Blackjack.Bot.Leaderboards;
using Blackjack.Data;

using Discord;
using Discord.WebSocket;

namespace Blackjack.Bot;

/// <summary>
/// Runs in the background for as long as the bot does, starting each new week on time
/// and posting the old week's results.
/// </summary>
/// <remarks>
/// It asks "is a reset due?" as soon as the bot connects, then every minute, instead of sleeping until Monday.
/// If the bot was offline at midnight, or the computer was asleep, the next check simply finds the reset due and runs it.
/// </remarks>
public sealed class WeeklyResetWorker(
    DiscordSocketClient client,
    WeeklyResetService weeklyReset,
    ActiveGameStore games,
    ChipCalendar calendar,
    ILogger<WeeklyResetWorker> logger) : BackgroundService
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan ConnectWaitInterval = TimeSpan.FromSeconds(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            // The results can't be posted until the bot is connected. Waiting for that first means a reset
            // missed while the bot was offline runs within seconds of starting, not a minute later.
            while (client.ConnectionState != ConnectionState.Connected)
            {
                await Task.Delay(ConnectWaitInterval, stoppingToken);
            }

            using var timer = new PeriodicTimer(CheckInterval);

            // "do ... while" runs the check once straight away, then again after every tick of the timer.
            do
            {
                await CheckAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown.
        }
    }

    private async Task CheckAsync(CancellationToken cancellationToken)
    {
        // If the connection drops later on, the reset waits until the bot is back online.
        if (client.ConnectionState != ConnectionState.Connected)
        {
            return;
        }

        try
        {
            var results = await weeklyReset.TryResetAsync(
                calendar.CurrentWeekStart(), LeaderboardView.TopCount, cancellationToken);

            if (results is null)
            {
                return;
            }

            // Last week's bets mustn't pay out into the new week, or a player could
            // keep their chips by leaving them in an unfinished game over the reset.
            games.Clear();

            logger.LogInformation("Weekly reset done. Posting results to {Count} servers", results.Count);

            foreach (var result in results)
            {
                await PostAsync(result);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // An error that escapes a BackgroundService stops the whole bot. Log it and try again next minute.
            logger.LogError(exception, "The weekly reset check failed");
        }
    }

    private async Task PostAsync(WeeklyResult result)
    {
        try
        {
            if (await client.GetChannelAsync(result.ChannelId) is not IMessageChannel channel)
            {
                logger.LogWarning("Leaderboard channel {ChannelId} no longer exists", result.ChannelId);
                return;
            }

            await channel.SendMessageAsync(embed: LeaderboardView.BuildResultsEmbed(result.TopPlayers));
        }
        catch (Exception exception)
        {
            // One server's deleted channel or changed permissions mustn't stop the others getting their results.
            logger.LogWarning(exception, "Couldn't post weekly results to channel {ChannelId}", result.ChannelId);
        }
    }
}
