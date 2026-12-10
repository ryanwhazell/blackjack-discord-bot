using Blackjack.Bot;
using Blackjack.Bot.Games;
using Discord;
using Discord.WebSocket;
using Discord.Interactions;

var builder = Host.CreateApplicationBuilder(args);

builder.Services
    .AddOptions<DiscordOptions>()
    .Bind(builder.Configuration.GetSection(DiscordOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddSingleton(new DiscordSocketClient(new DiscordSocketConfig
{
    GatewayIntents = GatewayIntents.Guilds
}));

builder.Services.AddSingleton(sp =>
    new InteractionService(sp.GetRequiredService<DiscordSocketClient>()));
builder.Services.AddSingleton<InteractionHandler>();
builder.Services.AddSingleton<ActiveGameStore>();

builder.Services.AddHostedService<BotWorker>();

builder.Build().Run();
