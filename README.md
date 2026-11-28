# Blackjack Discord Bot

![CI](https://github.com/ryanwhazell/blackjack-discord-bot/actions/workflows/ci.yml/badge.svg)


A Discord blackjack bot built with C# and .NET, using SQLite for persistence.
Players opt in, receive daily chips, play solo or at a shared table, and
compete on a weekly leaderboard. Controls are button-driven, with minimal
slash commands.

> **Status:** In early development. Project scaffolding complete.

## Tech Stack

- C# / .NET 11
- Discord.Net
- SQLite (EF Core)
- xUnit

## Project Structure

- `src/Blackjack.Core`: game rules and domain logic (no Discord dependency)
- `src/Blackjack.Data`: persistence layer
- `src/Blackjack.Bot`: Discord host and interactions
- `tests/Blackjack.Core.Tests`: unit tests

## Getting Started

Setup instructions coming once the bot connects to Discord.

## License

MIT