using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Play;

namespace Simulturn.Bots;

/// <summary>
/// Plays a game between bots, and lets the bots submit in a game a player without a bot takes part in
/// (<see cref="SubmitBots"/>). The engine and the maps do not roll dice, so a match follows from the
/// settings and the bots alone: the same bots on the same map play the same match.
/// </summary>
public static class Match
{
    /// <summary>
    /// Plays the game of the settings from its start, with one bot per player, keyed by player id.
    /// Every bot gets the view of its player and nothing else. Whoever wants to look at the game
    /// passes an observer: it gets the start of the game and then the result of every turn, with
    /// the full state and report. The bots never see it.
    /// </summary>
    /// <exception cref="ArgumentException">The bots are not exactly the players of the settings.</exception>
    /// <exception cref="InvalidBotCommandsException">A bot issued invalid commands.</exception>
    public static MatchResult Play(GameSettings settings, IReadOnlyDictionary<string, IBot> bots, MatchLimits limits, Action<TurnResult>? onTurn = null)
    {
        return Play(Game.Start(settings), bots, limits, onTurn);
    }

    /// <summary>
    /// Plays a game on from the turn it stands at, until it ends or reaches a limit. Whoever holds the
    /// game can go on with it afterwards. The observer gets the turn the game stands at first. The turn
    /// limit counts from the start of the game, the stalled turns from here.
    /// </summary>
    /// <exception cref="ArgumentException">The bots are not exactly the players of the game.</exception>
    /// <exception cref="InvalidBotCommandsException">A bot issued invalid commands.</exception>
    public static MatchResult Play(Game game, IReadOnlyDictionary<string, IBot> bots, MatchLimits limits, Action<TurnResult>? onTurn = null)
    {
        ImmutableArray<string> playerIds = game.Last.State.PlayerIds;
        if (!playerIds.ToHashSet().SetEquals(bots.Keys))
        {
            throw new ArgumentException(
                $"The bots ({string.Join(", ", bots.Keys.Order(StringComparer.Ordinal))}) are not the players of the game ({string.Join(", ", playerIds)}).",
                nameof(bots));
        }
        onTurn?.Invoke(game.Last);

        int stillTurns = 0;
        while (true)
        {
            GameState state = game.Last.State;
            switch (game.Standing.Outcome.Value)
            {
                case Victory victory:
                    return MatchResult.WonBy(victory.WinnerId, state.Turn);
                case MutualDefeat:
                    return MatchResult.Drawn(MatchEnd.MutualDefeat, state.Turn);
            }
            if (state.Turn >= limits.MaxTurns)
            {
                return MatchResult.Drawn(MatchEnd.TurnLimit, state.Turn);
            }
            if (stillTurns >= limits.StallTurns)
            {
                return MatchResult.Drawn(MatchEnd.Stall, state.Turn);
            }

            SubmitBots(game, bots);
            onTurn?.Invoke(game.Last);
            stillTurns = IsStill(game.Last.Report) ? stillTurns + 1 : 0;
        }
    }

    /// <summary>
    /// Lets every bot whose player the open turn still awaits look at the game and submit, in seat
    /// order. A player without a bot is left out: whoever plays against bots submits for itself. If
    /// nobody else is awaited, the turn is resolved afterwards.
    /// </summary>
    /// <exception cref="InvalidBotCommandsException">A bot issued invalid commands.</exception>
    public static void SubmitBots(Game game, IReadOnlyDictionary<string, IBot> bots)
    {
        foreach (string playerId in game.Awaited().Where(bots.ContainsKey))
        {
            PlayerGameState view = game.View(playerId);
            SubmissionAnswer answer = game.Submit(playerId, view.Turn, bots[playerId].GetCommands(view));
            switch (answer.Value)
            {
                case Accepted:
                    break;
                case Refused refused:
                    throw new InvalidBotCommandsException(playerId, view.Turn, refused.Validations);
                default:
                    throw new InvalidOperationException($"The submission of {playerId} on turn {view.Turn} was not taken: {answer}.");
            }
        }
    }

    /// <summary>
    /// Whether nothing happened in a turn: no fight, no destruction, no defeat, and for every
    /// player no movement, no income, no completed or canceled order and no change of matter.
    /// A new order costs matter, so a turn with one is never still.
    /// </summary>
    public static bool IsStill(TurnReport report)
    {
        return report.Fights.IsEmpty
            && report.Destructions.IsEmpty
            && report.Defeats.IsEmpty
            && report.Activities.Values.All(IsStill);
    }

    private static bool IsStill(PlayerActivityReport activity)
    {
        return activity.MatterBefore == activity.MatterAfter
            && activity.Incomes.IsEmpty
            && activity.Movements.IsEmpty
            && activity.CompletedTrainings.IsEmpty
            && activity.CompletedConstructions.IsEmpty
            && activity.CompletedResearches.IsEmpty
            && activity.CanceledTrainings.IsEmpty
            && activity.CanceledConstructions.IsEmpty
            && activity.CanceledResearches.IsEmpty;
    }
}
