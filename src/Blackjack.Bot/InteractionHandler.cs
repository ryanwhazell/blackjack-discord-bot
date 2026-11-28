using System.Reflection;
using Discord.Interactions;
using Discord.WebSocket;
using Microsoft.Extensions.Options;

namespace Blackjack.Bot;

// / <summary>
// / Connects Discord's interaction events (slash commands, button clicks) to the
// / C# methods that handle them.
// / </summary>

// Primary constructor: .NET's dependency injection supplies each of these
// automatically when the handler is created. The parameters are available
// throughout the class.
public sealed class InteractionHandler(
    // The live connection to Discord. We listen to its events.
    DiscordSocketClient client,
    // Discord.Net's command engine. It knows which C# method handles which command.
    InteractionService interactions,
    // Lets the command engine create module classes (like HelloModule) and give
    // them their own dependencies later (database, game services, etc.).
    IServiceProvider services,
    // Our settings, including the GuildId from user secrets.
    IOptions<DiscordOptions> options,
    // Writes to the same log output you see in the terminal.
    ILogger<InteractionHandler> logger)
{
    /// <summary>
    /// One-time setup. Called from BotWorker before the bot logs in.
    /// </summary>
    public async Task InitializeAsync()
    {
        // Scans this project for classes that inherit InteractionModuleBase
        // (like HelloModule) and reads their [SlashCommand] and
        // [ComponentInteraction] attributes. This builds the engine's lookup
        // table of "command name -> method to run". New modules you add later
        // are picked up automatically.
        await interactions.AddModulesAsync(Assembly.GetExecutingAssembly(), services);

        // Subscribe to two Discord events. "+=" means "when this event happens,
        // also call this method".
        // Ready fires once the bot has connected and is fully set up.
        client.Ready += OnReadyAsync;
        // InteractionCreated fires every time a user runs a slash command
        // or clicks a button.
        client.InteractionCreated += OnInteractionCreatedAsync;
    }

    /// <summary>
    /// Runs once when the bot finishes connecting. Registers the command list with Discord.
    /// </summary>
    private async Task OnReadyAsync()
    {
        // The test server ID from your user secrets (0 if you never set one).
        var guildId = options.Value.GuildId;

        if (guildId != 0)
        {
            // Registers commands to just your test server. Takes effect
            // instantly, which is what you want while developing.
            await interactions.RegisterCommandsToGuildAsync(guildId);
            logger.LogInformation("Registered commands to guild {GuildId}", guildId);
        }
        else
        {
            // No test server configured (e.g. production), so register for
            // every server the bot is in. Discord can take a while to
            // propagate global commands.
            await interactions.RegisterCommandsGloballyAsync();
            logger.LogInformation("Registered commands globally");
        }
    }

    /// <summary>
    /// Runs every time someone uses a slash command or clicks a button.
    /// </summary>
    private async Task OnInteractionCreatedAsync(SocketInteraction interaction)
    {
        // Wraps the raw interaction with helpful context (who ran it, which
        // server and channel, etc.). This is where Context.User in your
        // modules comes from.
        Console.WriteLine("This is just a test line!");
        var context = new SocketInteractionContext(client, interaction);

        // Hands off to the command engine, which looks up the matching method
        // (e.g. HelloAsync for /hello) and runs it. The command must respond
        // within 3 seconds.
        await interactions.ExecuteCommandAsync(context, services);
    }
}
