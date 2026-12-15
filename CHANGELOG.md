# Changelog

All notable changes to this project will be documented in this file.
Format based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project follows [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added
- Docker: a `Dockerfile` and `compose.yaml` to run the bot in a container, with the database on a persistent volume and settings from a `.env` file (see `.env.example`)
- CI: the Docker image is built on every pull request

## [0.1.0] - 2026-12-14

### Added
- Discord: weekly reset at midnight at the end of Sunday. The final top 5 is posted in each server's chosen channel, games in progress are ended, and all balances go back to zero. A reset missed while the bot was offline runs when it's back
- Data layer: `WeeklyResets` table and `WeeklyResetService`, which takes the standings and wipes balances in one transaction, with tests
- Discord: `/blackjack-leaderboard-channel` command for admins to choose the channel for the weekly results, or turn them off; it checks that the bot can post there. `/leaderboard` shows a hint until a channel is chosen
- Data layer: `GuildSettings` table and `GuildSettingsService` to save each server's leaderboard channel, with tests
- Discord: Play Again button on finished rounds, starting a new game at the round's starting bet; only the round's player can use it
- Core domain: `Round.InitialBet`, the bet a round started with, unchanged by doubling down, with a unit test
- Discord: `/leaderboard` command showing the server's top 5 players by balance and when the week resets (midnight at the end of Sunday, in the configured time zone)
- Data layer: `PlayerGuilds` table recording which servers each player has used the bot in, and `LeaderboardService` to rank a server's players, with tests
- Discord: real chips. `/blackjack` takes the bet from the player's balance (refusing bets they can't afford), Double Down charges the extra bet, and finished rounds pay out using `PayoutCalculator`; a double click can't pay out twice
- Discord: `/balance` command to view your chips
- Discord: `/leave` command to leave your current game, forfeiting the bet
- Daily allowance given automatically the first time a player uses a command each day, with the amount and time zone set in the `Chips` section of appsettings
- Database is created and migrated automatically when the bot starts
- Data layer: EF Core with SQLite, a `Players` table (Discord ID and chip balance, never negative) with its first migration, and `PlayerAccountService` to read, add and spend chips, with tests against an in-memory SQLite database
- `dotnet-ef` as a local tool (`dotnet tool restore`) for creating migrations
- Core domain: `PayoutCalculator` that returns the chips paid back for each outcome (win 1:1, blackjack 3:2 rounded up, push returns the bet), with unit tests
- Discord: `/blackjack [bet]` slash command for solo games, with Hit, Stand and Double Down buttons that edit the game message in place; only the player who started a game can press its buttons
- Bot test project with unit tests for `ActiveGameStore`
- Core domain: `Round.Bet` (validated as greater than zero), `Round.CanDoubleDown`, and `Round.DoubleDown()`, which doubles the bet, draws one card, and stands unless the player busts, with unit tests
- Core domain: `Round.Hit()` and `Round.Stand()`, with the dealer playing out their hand on stand, auto-stand on 21, and errors for acting on a finished round, with unit tests
- Core domain: `Round` that deals the opening two cards each to player and dealer (alternating, player first) and ends the round immediately on a blackjack, with unit tests
- Core domain: `Deck.Stacked(...)` test helper for creating deterministic decks with cards in a specified draw order
- Core domain: `OutcomeEvaluator` and `Outcome` that decide the result of a finished hand against the dealer, with unit tests
- Core domain: `Dealer` with rules for assessing when a dealer stands, and hits, with unit tests.
- Core domain: `Hand` with Ace-aware scoring, bust, blackjack, and soft-hand detection, with unit tests
- Core domain: `Card`, `Rank`, and `Suit` types, plus a `Deck` that supports shuffling (Fisher-Yates) and drawing, with unit tests
- Interaction handler and `/hello` slash command with a button, as the pattern for future commands.
- Discord bot connects and logs in via token from configuration.
- Initial solution scaffold: Core, Data, Bot, and test projects.
- Created README.md and CHANGELOG.md files.

### Changed
- Discord: a player can only have one game at a time. `/blackjack` during a game shows that game again, instead of replacing it and losing its bet

### Removed
- Placeholder `/hello` command, now replaced by `/blackjack` as the example of a slash command with buttons

[Unreleased]: https://github.com/ryanwhazell/blackjack-discord-bot/compare/v0.1.0...HEAD
[0.1.0]: https://github.com/ryanwhazell/blackjack-discord-bot/releases/tag/v0.1.0
