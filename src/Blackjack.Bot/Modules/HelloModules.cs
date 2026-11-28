using Discord;
using Discord.Interactions;

namespace Blackjack.Bot.Modules;

public sealed class HelloModule : InteractionModuleBase<SocketInteractionContext>
{
    [SlashCommand("hello", "Say hello to the bot")]
    public async Task HelloAsync()
    {
        var components = new ComponentBuilder()
            .WithButton("Say hi back", "hello-button")
            .Build();

        await RespondAsync($"Hello, {Context.User.Mention}!", components: components);
    }

    [ComponentInteraction("hello-button")]
    public async Task HelloButtonAsync()
    {
        await RespondAsync("Hi! This reply came from a button.", ephemeral: true);
    }
}
