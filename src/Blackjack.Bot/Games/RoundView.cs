using Blackjack.Core;

using Discord;

namespace Blackjack.Bot.Games;

/// <summary>
/// Turns a <see cref="Round"/> into what Discord shows: an embed for the table and a row of buttons.
/// Only reads the round; all game rules stay in Blackjack.Core.
/// </summary>
public static class RoundView
{
    private const string HiddenCard = "🂠";

    public static Embed BuildEmbed(Round round, string playerName)
    {
        var embed = new EmbedBuilder()
            .WithTitle("Blackjack")
            .WithDescription($"Bet: **{round.Bet}**")
            .AddField("Dealer", DescribeDealer(round))
            .AddField(playerName, DescribeHand(round.PlayerHand))
            .WithColor(ColorFor(round.Outcome));

        if (round.Outcome is { } outcome)
        {
            embed.AddField("Result", DescribeOutcome(outcome));
        }

        return embed.Build();
    }

    public static MessageComponent BuildButtons(ActiveGame game)
    {
        var round = game.Round;
        var gameId = game.Id;
        var buttons = new ComponentBuilder();

        // A finished round only offers Play Again, at the bet it started with (not a doubled one).
        if (round.IsOver)
        {
            buttons.WithButton(
                $"Play again ({round.InitialBet})",
                GameButtons.PlayAgainIdFor(game.PlayerId, round.InitialBet),
                ButtonStyle.Primary);

            return buttons.Build();
        }

        buttons.WithButton("Hit", GameButtons.IdFor(GameButtons.Hit, gameId), ButtonStyle.Primary);
        buttons.WithButton("Stand", GameButtons.IdFor(GameButtons.Stand, gameId), ButtonStyle.Secondary);

        if (round.CanDoubleDown)
        {
            buttons.WithButton("Double Down", GameButtons.IdFor(GameButtons.DoubleDown, gameId), ButtonStyle.Success);
        }

        return buttons.Build();
    }

    private static string DescribeDealer(Round round)
    {
        // While the player is still deciding, the dealer's second card stays face down, as at a real table.
        if (!round.IsOver)
        {
            return $"{FormatCard(round.DealerHand.Cards[0])}  {HiddenCard}  (?)";
        }

        return DescribeHand(round.DealerHand);
    }

    private static string DescribeHand(Hand hand)
    {
        var cards = string.Join("  ", hand.Cards.Select(FormatCard));
        var total = hand.IsSoft ? $"soft {hand.Value}" : hand.Value.ToString();

        return $"{cards}  ({total})";
    }

    private static string FormatCard(Card card)
    {
        var rank = card.Rank switch
        {
            Rank.Ace => "A",
            Rank.Jack => "J",
            Rank.Queen => "Q",
            Rank.King => "K",
            _ => ((int)card.Rank).ToString()
        };

        var suit = card.Suit switch
        {
            Suit.Clubs => "♣",
            Suit.Diamonds => "♦",
            Suit.Hearts => "♥",
            _ => "♠"
        };

        return $"`{rank}{suit}`";
    }

    private static string DescribeOutcome(Outcome outcome)
    {
        return outcome switch
        {
            Outcome.PlayerBlackjack => "Blackjack! You win.",
            Outcome.PlayerWins => "You win!",
            Outcome.DealerBlackjack => "Dealer has blackjack. You lose.",
            Outcome.DealerWins => "Dealer wins.",
            _ => "Push. It's a tie."
        };
    }

    private static Color ColorFor(Outcome? outcome)
    {
        return outcome switch
        {
            null => Color.Blue,
            Outcome.PlayerWins or Outcome.PlayerBlackjack => Color.Green,
            Outcome.DealerWins or Outcome.DealerBlackjack => Color.Red,
            _ => Color.LightGrey
        };
    }
}
