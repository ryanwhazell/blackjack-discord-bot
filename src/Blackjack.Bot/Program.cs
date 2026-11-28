using Blackjack.Bot;
using Discord;
using Discord.WebSocket;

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

builder.Services.AddHostedService<BotWorker>();

builder.Build().Run();
