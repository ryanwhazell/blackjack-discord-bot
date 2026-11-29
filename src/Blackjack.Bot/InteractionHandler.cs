using System.Reflection;
using Discord.Interactions;
using Discord.WebSocket;
using Microsoft.Extensions.Options;

namespace Blackjack.Bot;

public sealed class InteractionHandler(
    DiscordSocketClient client,
    InteractionService interactions,
    IServiceProvider services,
    IOptions<DiscordOptions> options,
    ILogger<InteractionHandler> logger)
{
    public async Task InitializeAsync()
    {
        await interactions.AddModulesAsync(Assembly.GetExecutingAssembly(), services);

        client.Ready += OnReadyAsync;
        client.InteractionCreated += OnInteractionCreatedAsync;
    }

    private async Task OnReadyAsync()
    {
        var guildId = options.Value.GuildId;

        if (guildId != 0)
        {
            await interactions.RegisterCommandsToGuildAsync(guildId);
            logger.LogInformation("Registered commands to guild {GuildId}", guildId);
        }
        else
        {
            await interactions.RegisterCommandsGloballyAsync();
            logger.LogInformation("Registered commands globally");
        }
    }

    private async Task OnInteractionCreatedAsync(SocketInteraction interaction)
    {
        var context = new SocketInteractionContext(client, interaction);
        var result = await interactions.ExecuteCommandAsync(context, services);

        if (!result.IsSuccess)
        {
            logger.LogWarning(
                "Discord interaction {InteractionId} failed: {Error} - {Reason}",
                interaction.Id,
                result.Error,
                result.ErrorReason);
        }
    }
}
