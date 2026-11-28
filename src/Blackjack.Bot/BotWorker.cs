using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.Options;

namespace Blackjack.Bot;

public sealed class BotWorker(
    DiscordSocketClient client,
    InteractionHandler interactionHandler,
    IOptions<DiscordOptions> options,
    ILogger<BotWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        client.Log += OnLogAsync;
        client.Ready += OnReadyAsync;

        await interactionHandler.InitializeAsync();

        await client.LoginAsync(TokenType.Bot, options.Value.Token);
        await client.StartAsync();

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown.
        }
        finally
        {
            await client.StopAsync();
        }
    }

    private Task OnReadyAsync()
    {
        logger.LogInformation("Connected to Discord as {User}", client.CurrentUser.Username);
        return Task.CompletedTask;
    }

    private Task OnLogAsync(LogMessage message)
    {
        var level = message.Severity switch
        {
            LogSeverity.Critical => LogLevel.Critical,
            LogSeverity.Error => LogLevel.Error,
            LogSeverity.Warning => LogLevel.Warning,
            LogSeverity.Info => LogLevel.Information,
            LogSeverity.Verbose => LogLevel.Debug,
            _ => LogLevel.Trace
        };

        logger.Log(level, message.Exception, "{Source}: {Message}", message.Source, message.Message);
        return Task.CompletedTask;
    }
}
