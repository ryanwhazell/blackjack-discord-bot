# Blackjack Discord Bot

![CI](https://github.com/ryanwhazell/blackjack-discord-bot/actions/workflows/ci.yml/badge.svg)

A Discord blackjack bot built with C# and .NET, using SQLite for persistence.
Players opt in, receive daily chips, play solo or at a shared table, and
compete on a weekly leaderboard. Controls are button-driven, with minimal
slash commands.

> **Status:** In development. Solo games are playable in Discord; chips and the leaderboard are next.

## Commands

- `/blackjack [bet]`: start a solo game against the dealer. The bet is optional and defaults to 1.
  Play with the **Hit**, **Stand** and **Double Down** buttons on the game message.

## Tech Stack

- C# / .NET 11
- Discord.Net
- SQLite with EF Core
- xUnit

## Project Structure

- `src/Blackjack.Core`: game rules and domain logic (no Discord dependency)
- `src/Blackjack.Data`: persistence layer (EF Core + SQLite): player balances and migrations
- `src/Blackjack.Bot`: Discord host, commands and buttons
- `tests/Blackjack.Core.Tests`: unit tests for the game rules
- `tests/Blackjack.Bot.Tests`: unit tests for the bot
- `tests/Blackjack.Data.Tests`: tests for the data layer, run against an in-memory SQLite database

## Getting Started

### Prerequisites

- [.NET 11 SDK](https://dotnet.microsoft.com/download)
- A Discord server where you can add bots

### 1. Create the Discord bot

1. In the [Discord Developer Portal](https://discord.com/developers/applications), create an application and add a bot to it.
2. Copy the bot's token.
3. Under **OAuth2 → URL Generator**, select the `bot` and `applications.commands` scopes, then open the generated URL to invite the bot to your server.

### 2. Configure it

The bot reads its settings from [user secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets), so the token never ends up in the repository.

```
dotnet user-secrets set "Discord:Token" "<your bot token>" --project src/Blackjack.Bot
dotnet user-secrets set "Discord:GuildId" "<your server ID>" --project src/Blackjack.Bot
```

`GuildId` is optional. With it, commands register to that server instantly, which is handy for development.
Without it, commands register globally, which can take a while to show up.

### 3. Run it

```
dotnet run --project src/Blackjack.Bot
```

### Run the tests

```
dotnet test
```

## Roadmap

- [x] Core game rules: deck, hand scoring, dealer, outcomes
- [x] Rounds with Hit, Stand and Double Down
- [x] Solo games in Discord with buttons
- [ ] Chips: daily allowance, payouts and balances, stored in SQLite
- [ ] Weekly reset and top-5 leaderboard
- [ ] Shared multiplayer table, one per server, with turn timers
- [ ] REST API
- [ ] Continuous delivery: versioned releases deployed to hosting

## License

MIT
