# Blackjack Discord Bot

![CI](https://github.com/ryanwhazell/blackjack-discord-bot/actions/workflows/ci.yml/badge.svg)

A Discord blackjack bot built with C# and .NET, using SQLite for persistence.
Players get daily chips automatically, play solo or at a shared table, and
compete on a weekly leaderboard. Controls are button-driven, with minimal
slash commands.

> **Status:** Early access (v0.1.0). Solo games with real chips and a weekly leaderboard are playable in Discord.

## Commands

- `/blackjack [bet]`: start a solo game against the dealer. The bet is optional and defaults to 1,
  and is taken from your balance when the game starts. Play with the **Hit**, **Stand** and
  **Double Down** buttons on the game message. Double Down takes the same bet again.
  When the round ends, **Play again** starts a new game with the same starting bet.
- `/balance`: see how many chips you have.
- `/leave`: leave your current game. Your bet is not returned.
- `/leaderboard`: see this server's top 5 players by balance, and when the week resets.
  Players appear on a server's leaderboard once they've used the bot there.

You can only play one game at a time: finish or leave your current game before starting another.
If you try `/blackjack` while a game is in progress, the bot shows you that game again.

The first of these commands you use each day also gives you your daily chips.

Every week ends at midnight on Sunday. Each server's final top 5 is posted in its chosen channel,
and everyone's balance goes back to zero. Games still in progress at that point are ended.
If the bot is offline at the time, it does this when it next starts.

### For server admins

- `/blackjack-leaderboard-channel`: run it in the channel where the weekly results should be posted.
  Set `off` to `True` to stop posting them. Needs the **Manage Server** permission.

To keep the bot's commands to certain channels, use Discord's own settings:
**Server Settings → Integrations**, then pick the bot.

## Tech Stack

- C# / .NET 11
- Discord.Net
- SQLite with EF Core
- xUnit
- GitHub Actions for CI: every pull request and push to `main` is built and tested, and the Docker image is built
- Docker and Docker Compose

## Project Structure

- `src/Blackjack.Core`: game rules and domain logic (no Discord dependency)
- `src/Blackjack.Data`: persistence layer (EF Core + SQLite): player balances, server settings and migrations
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

The database file is created, and kept up to date with migrations, when the bot starts.
Running locally uses the Development settings, which keep data in `blackjack-dev.db`.

### Run it with Docker

This is how the real bot runs: in a container, with its database on a volume that survives updates.
It needs [Docker Desktop](https://www.docker.com/products/docker-desktop/) (or Docker on Linux).

1. Copy `.env.example` to `.env` and fill in the bot's token. Git ignores `.env`, so the token stays private.
2. Build and start it:

   ```
   docker compose up -d --build
   ```

3. Check that it connected: `docker compose logs -f bot` (Ctrl+C stops following the logs, not the bot).

To update to a new version, pull the code and run the same `up` command again. The database is kept in the
`blackjack-data` volume, so balances carry over. `docker compose down` stops the bot and also keeps the volume;
only `docker compose down -v` deletes it.

### Chip settings

The `Chips` section of `src/Blackjack.Bot/appsettings.json` controls:

- `DailyAllowance`: chips given once a day (default 100)
- `TimeZone`: the IANA time zone that decides when a new day or week starts, such as `America/New_York`

### Run the tests

```
dotnet test
```

### Database migrations

The database structure is managed with EF Core migrations in `src/Blackjack.Data/Migrations`.
After changing an entity or `BlackjackDbContext`, create a migration for the change:

```
dotnet tool restore
dotnet ef migrations add <Name> --project src/Blackjack.Data
```

`dotnet tool restore` only needs running once per clone; it installs the pinned `dotnet-ef` version.

## Roadmap

- [x] Continuous integration: build and tests run on every pull request (GitHub Actions)
- [x] Core game rules: deck, hand scoring, dealer, outcomes
- [x] Rounds with Hit, Stand and Double Down
- [x] Solo games in Discord with buttons
- [x] Payout rules and balance storage (SQLite)
- [x] Real chips in the bot: daily allowance, bets from your balance, `/balance`
- [x] `/leaderboard`: each server's top 5
- [x] `/blackjack-leaderboard-channel`: admins choose where weekly results are posted
- [x] Weekly reset: post the final top 5 to the chosen channel, then wipe balances
- [x] Play Again button on finished rounds
- [x] Docker image for the bot, with the SQLite database on a persistent volume
- [ ] Continuous delivery: publishing a release deploys the new version automatically ([#26](https://github.com/ryanwhazell/blackjack-discord-bot/issues/26))
- [ ] Keep players' bets safe when the bot restarts ([#24](https://github.com/ryanwhazell/blackjack-discord-bot/issues/24))
- [ ] Shared multiplayer table, one per server, with turn timers ([#25](https://github.com/ryanwhazell/blackjack-discord-bot/issues/25))
- [ ] REST API

## License

MIT
