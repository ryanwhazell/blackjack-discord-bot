using Blackjack.Bot.Games;
using Blackjack.Core;
using Blackjack.Data;

using Discord.Interactions;
using Discord.WebSocket;

using Microsoft.Extensions.Options;

namespace Blackjack.Bot.Modules;

/// <summary>
/// The /blackjack command and its Hit, Stand and Double Down buttons, for solo games.
/// </summary>
public sealed class BlackjackModule(
    ActiveGameStore games,
    PlayerAccountService playerAccount,
    ChipCalendar calendar,
    IOptions<ChipOptions> chipOptions) : InteractionModuleBase<SocketInteractionContext>
{
    [SlashCommand("blackjack", "Play a round of blackjack against the dealer")]
    public async Task StartAsync(
        // MinValue makes Discord itself refuse a bet below 1, before it ever reaches the bot.
        [Summary(description: "How many chips to bet")][MinValue(1)] int bet = 1)
    {
        var allowanceNotice = await ClaimDailyAllowanceAsync();

        var deck = new Deck();
        deck.Shuffle();

        var round = new Round(deck, bet);
        var game = games.Start(Context.User.Id, round);

        // A blackjack on the deal ends the round before the player can press anything.
        if (round.IsOver)
        {
            games.End(game);
        }

        await RespondAsync(
            text: allowanceNotice,
            embed: RoundView.BuildEmbed(round, PlayerName),
            components: RoundView.BuildButtons(round, game.Id));
    }

    [SlashCommand("balance", "View your current chips")]
    public async Task BalanceAsync()
    {
        var allowanceNotice = await ClaimDailyAllowanceAsync();
        var balance = await playerAccount.GetBalanceAsync(Context.User.Id);

        var message = $"Your balance is: **{balance}** chips.";

        if (allowanceNotice is not null)
        {
            message = allowanceNotice + "\n" + message;
        }

        await RespondAsync(message, ephemeral: true);
    }

    // The "*" captures the part of the custom ID after the prefix, which is the game ID.
    [ComponentInteraction(GameButtons.Hit + ":*")]
    public Task HitAsync(string gameId) => PlayAsync(gameId, round => round.Hit());

    [ComponentInteraction(GameButtons.Stand + ":*")]
    public Task StandAsync(string gameId) => PlayAsync(gameId, round => round.Stand());

    [ComponentInteraction(GameButtons.DoubleDown + ":*")]
    public Task DoubleDownAsync(string gameId) => PlayAsync(gameId, round => round.DoubleDown());

    /// <summary>
    /// Gives the player today's allowance if they haven't had it yet. Call at the start of each slash command.
    /// </summary>
    /// <returns>A message to show the player if chips were given; otherwise null.</returns>
    private async Task<string?> ClaimDailyAllowanceAsync()
    {
        var amount = chipOptions.Value.DailyAllowance;
        var claimed = await playerAccount.TryClaimDailyAllowanceAsync(Context.User.Id, calendar.Today(), amount);

        return claimed ? $"🎁 You received your daily **{amount}** chips!" : null;
    }

    private string PlayerName => Context.User.GlobalName ?? Context.User.Username;

    private async Task PlayAsync(string gameId, Action<Round> move)
    {
        // Find only returns a game when the clicker is its player and it is still in play,
        // so other users can't press someone else's buttons.
        if (!Guid.TryParse(gameId, out var id) || games.Find(Context.User.Id, id) is not { } game)
        {
            await RespondAsync(
                "This isn't your game, or it has already finished. Start your own with `/blackjack`.",
                ephemeral: true);
            return;
        }

        // A fast double click can deliver two clicks at once. Round isn't built for
        // simultaneous use, so only one move runs at a time per game.
        bool moveAllowed;
        lock (game)
        {
            try
            {
                move(game.Round);
                moveAllowed = true;
            }
            catch (InvalidOperationException)
            {
                // Round refused the move, for example a second click after the round ended.
                moveAllowed = false;
            }
        }

        if (!moveAllowed)
        {
            await RespondAsync("That move isn't available any more.", ephemeral: true);
            return;
        }

        if (game.Round.IsOver)
        {
            games.End(game);
        }

        // Edit the game message in place instead of posting a new one for every click.
        var click = (SocketMessageComponent)Context.Interaction;
        await click.UpdateAsync(message =>
        {
            message.Embed = RoundView.BuildEmbed(game.Round, PlayerName);
            message.Components = RoundView.BuildButtons(game.Round, game.Id);
        });
    }
}
