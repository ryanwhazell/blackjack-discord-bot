using Blackjack.Bot;
using Blackjack.Bot.Games;
using Blackjack.Data;
using Discord;
using Discord.WebSocket;
using Discord.Interactions;

var builder = Host.CreateApplicationBuilder(args);

builder.Services
    .AddOptions<DiscordOptions>()
    .Bind(builder.Configuration.GetSection(DiscordOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services
    .AddOptions<ChipOptions>()
    .Bind(builder.Configuration.GetSection(ChipOptions.SectionName))
    .ValidateDataAnnotations()
    .Validate(
        chips => TimeZoneInfo.TryFindSystemTimeZoneById(chips.TimeZone, out _),
        $"{ChipOptions.SectionName}:TimeZone is not a recognised time zone ID, such as \"America/New_York\".")
    .ValidateOnStart();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ChipCalendar>();
builder.Services.AddSingleton<PlayerCheckIn>();

var connectionString = builder.Configuration.GetConnectionString("Blackjack")
    ?? throw new InvalidOperationException("Connection string 'Blackjack' is missing from configuration.");

builder.Services.AddBlackjackData(connectionString);

builder.Services.AddSingleton(new DiscordSocketClient(new DiscordSocketConfig
{
    GatewayIntents = GatewayIntents.Guilds
}));

builder.Services.AddSingleton(sp =>
    new InteractionService(sp.GetRequiredService<DiscordSocketClient>()));
builder.Services.AddSingleton<InteractionHandler>();
builder.Services.AddSingleton<ActiveGameStore>();

builder.Services.AddHostedService<BotWorker>();
builder.Services.AddHostedService<WeeklyResetWorker>();

var host = builder.Build();

// Create or update the database before the bot connects, so no command can run against missing tables.
await host.Services.MigrateBlackjackDatabaseAsync();

await host.RunAsync();
