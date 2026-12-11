using Blackjack.Bot.Games;
using Blackjack.Core;
using Blackjack.Data;

using Discord.Interactions;
using Discord.WebSocket;

namespace Blackjack.Bot.Modules;

/// <summary>
/// Solo games: the /blackjack command with its Hit, Stand and Double Down buttons, plus /balance and /leave.
/// </summary>
public sealed class BlackjackModule(
    ActiveGameStore games,
    PlayerAccountService playerAccount,
    PlayerCheckIn checkIn) : InteractionModuleBase<SocketInteractionContext>
{
    // Holds no state, so one shared instance is enough.
    private static readonly PayoutCalculator Payouts = new();

    [SlashCommand("blackjack", "Play a round of blackjack against the dealer")]
    public Task StartAsync(
        // MinValue makes Discord itself refuse a bet below 1, before it ever reaches the bot.
        [Summary(description: "How many chips to bet")][MinValue(1)] int bet = 1) => StartGameAsync(bet);

    // The two "*"s capture the player ID and the bet from the custom ID, "bj-again:{player ID}:{bet}".
    [ComponentInteraction(GameButtons.PlayAgain + ":*:*")]
    public async Task PlayAgainAsync(string playerId, string bet)
    {
        // Only the player whose round it was can use its Play Again button. The bet is checked too:
        // custom IDs come from our own buttons, but it costs nothing to refuse anything malformed.
        if (!ulong.TryParse(playerId, out var ownerId) || ownerId != Context.User.Id
            || !int.TryParse(bet, out var amount) || amount < 1)
        {
            await RespondAsync("This isn't your game. Start your own with `/blackjack`.", ephemeral: true);
            return;
        }

        await StartGameAsync(amount);
    }

    /// <summary>
    /// Starts a new game for the player, from either the /blackjack command or a Play Again button.
    /// The reply is a new message, so the finished round above it stays visible.
    /// </summary>
    private async Task StartGameAsync(int bet)
    {
        var allowanceNotice = await CheckInAsync();

        // Checked before the bet so the player hears about their unfinished game rather than,
        // say, a low balance. This check is only for the message: TryStart below is what actually
        // guarantees one game per player, even if two commands arrive at once.
        if (games.FindCurrent(Context.User.Id) is { } current)
        {
            await ShowGameInProgressAsync(current, allowanceNotice);
            return;
        }

        // Takes the bet from the player's balance. If they can't afford it, nothing is taken and no game starts.
        if (!await playerAccount.TrySpendChipsAsync(Context.User.Id, bet))
        {
            // Only reached when the bet failed, so the balance is only looked up when it's needed for the message.
            var balance = await playerAccount.GetBalanceAsync(Context.User.Id);
            await RespondAsync(
                JoinLines(allowanceNotice, $"You can't bet **{bet}** chips. Your balance is **{balance}**."),
                ephemeral: true);
            return;
        }

        var deck = new Deck();
        deck.Shuffle();

        var round = new Round(deck, bet);

        // Only fails if another /blackjack from this player started a game since the check above.
        // The bet was already taken, so it is given back.
        if (!games.TryStart(Context.User.Id, round, out var game))
        {
            await playerAccount.AddChipsAsync(Context.User.Id, bet);
            await ShowGameInProgressAsync(game, allowanceNotice);
            return;
        }

        // A blackjack on the deal ends the round before the player can press anything.
        var payoutNotice = round.IsOver ? await SettleAsync(game) : null;

        await RespondAsync(
            text: JoinLines(allowanceNotice, payoutNotice),
            embed: RoundView.BuildEmbed(round, PlayerName),
            components: RoundView.BuildButtons(game));
    }

    [SlashCommand("balance", "View your current chips")]
    public async Task BalanceAsync()
    {
        var allowanceNotice = await CheckInAsync();
        var balance = await playerAccount.GetBalanceAsync(Context.User.Id);

        await RespondAsync(JoinLines(allowanceNotice, $"Your balance is **{balance}** chips."), ephemeral: true);
    }

    [SlashCommand("leave", "Leave your current game. Your bet is not returned.")]
    public async Task LeaveAsync()
    {
        var allowanceNotice = await CheckInAsync();

        // TryEnd can still fail after FindCurrent found a game: a button click may have finished
        // the round in between. Either way there is no game left to leave.
        if (games.FindCurrent(Context.User.Id) is not { } game || !games.TryEnd(game))
        {
            await RespondAsync(JoinLines(allowanceNotice, "You don't have a game in progress."), ephemeral: true);
            return;
        }

        // Nothing is paid back: the bet was taken when the game started, so leaving simply keeps it.
        await RespondAsync(
            JoinLines(allowanceNotice, $"You left your game and forfeited **{game.Round.Bet}** chips."),
            ephemeral: true);
    }

    // The "*" captures the part of the custom ID after the prefix, which is the game ID.
    [ComponentInteraction(GameButtons.Hit + ":*")]
    public Task HitAsync(string gameId) => PlayAsync(gameId, round => round.Hit());

    [ComponentInteraction(GameButtons.Stand + ":*")]
    public Task StandAsync(string gameId) => PlayAsync(gameId, round => round.Stand());

    [ComponentInteraction(GameButtons.DoubleDown + ":*")]
    public Task DoubleDownAsync(string gameId) => PlayAsync(gameId, round => round.DoubleDown(), doublesBet: true);

    /// <summary>
    /// Gives the player today's allowance if they haven't had it yet, and records this server for its
    /// leaderboard. Call at the start of each slash command.
    /// </summary>
    /// <returns>A message to show the player if chips were given; otherwise null.</returns>
    private Task<string?> CheckInAsync() => checkIn.CheckInAsync(Context.User.Id, Context.Guild?.Id);

    /// <summary>
    /// Tells the player they must finish or leave their current game, and shows it again with working
    /// buttons, so they can carry on even if the original message has scrolled out of sight.
    /// </summary>
    private Task ShowGameInProgressAsync(ActiveGame game, string? allowanceNotice)
    {
        var notice = $"You already have a game going. Finish it below, or use `/leave` to forfeit your **{game.Round.Bet}** chips.";

        // Ephemeral: only this player sees it, and it doesn't clutter the channel with a second copy of the table.
        return RespondAsync(
            text: JoinLines(allowanceNotice, notice),
            embed: RoundView.BuildEmbed(game.Round, PlayerName),
            components: RoundView.BuildButtons(game),
            ephemeral: true);
    }

    /// <summary>
    /// Ends a finished game and pays the player what the outcome returns (nothing for a loss).
    /// </summary>
    /// <returns>A message about the payout and new balance, or null if another click already settled this game.</returns>
    private async Task<string?> SettleAsync(ActiveGame game)
    {
        // Only the caller that actually ends the game pays out, so a double click can't pay twice.
        if (!games.TryEnd(game))
        {
            return null;
        }

        var round = game.Round;
        var returned = Payouts.ChipsReturned(round.Outcome!.Value, round.Bet);

        if (returned > 0)
        {
            await playerAccount.AddChipsAsync(game.PlayerId, returned);
        }

        var balance = await playerAccount.GetBalanceAsync(game.PlayerId);
        var result = returned > 0 ? $"💰 **{returned}** chips paid out." : "No chips back this time.";

        return $"{result} Your balance is **{balance}**.";
    }

    /// <summary>Joins the messages that aren't null onto separate lines, or returns null if there are none.</summary>
    private static string? JoinLines(params string?[] lines)
    {
        var present = lines.Where(line => line is not null).ToArray();

        return present.Length > 0 ? string.Join("\n", present) : null;
    }

    private string PlayerName => Context.User.GlobalName ?? Context.User.Username;

    /// <param name="doublesBet">
    /// True for Double Down: the player pays their bet again before the move, and gets it back if the move is refused.
    /// </param>
    private async Task PlayAsync(string gameId, Action<Round> move, bool doublesBet = false)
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

        // Double Down costs the bet again. It's paid before the move, because the payment needs the
        // database (async), and code inside a lock can't await.
        var extraBet = 0;
        if (doublesBet)
        {
            if (!game.Round.CanDoubleDown)
            {
                await RespondAsync("That move isn't available any more.", ephemeral: true);
                return;
            }

            extraBet = game.Round.Bet;

            if (!await playerAccount.TrySpendChipsAsync(Context.User.Id, extraBet))
            {
                var balance = await playerAccount.GetBalanceAsync(Context.User.Id);
                await RespondAsync(
                    $"Doubling down costs another **{extraBet}** chips. Your balance is **{balance}**.",
                    ephemeral: true);
                return;
            }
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
            // A Double Down that was paid for but refused (say, a second click got there first) is refunded.
            if (extraBet > 0)
            {
                await playerAccount.AddChipsAsync(Context.User.Id, extraBet);
            }

            await RespondAsync("That move isn't available any more.", ephemeral: true);
            return;
        }

        var payoutNotice = game.Round.IsOver ? await SettleAsync(game) : null;

        // Edit the game message in place instead of posting a new one for every click.
        var click = (SocketMessageComponent)Context.Interaction;
        await click.UpdateAsync(message =>
        {
            if (payoutNotice is not null)
            {
                message.Content = payoutNotice;
            }

            message.Embed = RoundView.BuildEmbed(game.Round, PlayerName);
            message.Components = RoundView.BuildButtons(game);
        });
    }
}
