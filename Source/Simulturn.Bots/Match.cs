using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Play;

namespace Simulturn.Bots;

/// <summary>
/// Plays one game between bots to its end. The engine and the maps do not roll dice, so a match
/// follows from the settings and the bots alone: the same bots on the same map play the same match.
/// </summary>
public static class Match
{
    /// <summary>
    /// Plays the game of the settings with one bot per player, keyed by player id.
    /// Every bot gets the view of its player and nothing else. Whoever wants to look at the game
    /// passes an observer: it gets the start of the game and then the result of every turn, with
    /// the full state and report. The bots never see it.
    /// </summary>
    /// <exception cref="ArgumentException">The bots are not exactly the players of the settings.</exception>
    /// <exception cref="InvalidBotCommandsException">A bot issued invalid commands.</exception>
    public static MatchResult Play(GameSettings settings, IReadOnlyDictionary<string, IBot> bots, MatchLimits limits, Action<TurnResult>? onTurn = null)
    {
        Game game = Game.Start(settings);
        if (!game.Last.State.PlayerStates.Keys.ToHashSet().SetEquals(bots.Keys))
        {
            throw new ArgumentException(
                $"The bots ({string.Join(", ", bots.Keys.Order(StringComparer.Ordinal))}) are not the players of the settings ({string.Join(", ", settings.SeatOrder())}).",
                nameof(bots));
        }
        onTurn?.Invoke(game.Last);

        int stillTurns = 0;
        while (true)
        {
            GameState state = game.Last.State;
            switch (Standing.Of(state).Outcome.Value)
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

            foreach (string playerId in game.Awaited())
            {
                PlayerGameState view = game.View(playerId);
                SubmissionAnswer answer = game.Submit(playerId, view.Turn, bots[playerId].GetCommands(view));
                switch (answer.Value)
                {
                    case Accepted:
                        break;
                    case Refused refused:
                        throw new InvalidBotCommandsException(playerId, state.Turn, refused.Validations);
                    default:
                        throw new InvalidOperationException($"The submission of {playerId} on turn {state.Turn} was not taken: {answer}.");
                }
            }
            onTurn?.Invoke(game.Last);
            stillTurns = IsStill(game.Last.Report) ? stillTurns + 1 : 0;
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
