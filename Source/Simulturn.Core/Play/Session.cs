using Simulturn.Core.Engine;
using Simulturn.Core.Model;
using Simulturn.Core.Model.Commands;
using Simulturn.Core.Model.Report;
using Simulturn.Core.Model.State;
using Simulturn.Core.Model.State.Validation;

namespace Simulturn.Core.Play;

/// <summary>
/// The course of a game around the engine: the players submit their commands one by one, and
/// the turn is resolved once all of them have. A human, a bot and a server call the same
/// functions; who plays a player is not known here. Nothing is kept and nobody is called:
/// whoever runs the game holds the <see cref="GameSession"/> and sees to it that the players submit.
/// </summary>
public static class Session
{
    /// <summary>
    /// A new game: the start state of the settings, no turn played.
    /// </summary>
    public static GameSession Start(GameSettings settings)
    {
        return new GameSession()
        {
            Turns = [],
            Pending = TurnCommands.Empty,
            Current = Game.Start(settings)
        };
    }

    /// <summary>
    /// What the player sees now. The only way from a session to a player: nothing else of a
    /// session is handed to one.
    /// </summary>
    public static PlayerGameState View(GameSession session, string playerId)
    {
        return FogOfWar.GetPlayerGameState(session.Current, playerId);
    }

    /// <summary>
    /// The players who still have to submit for the open turn, in seat order: everyone who is
    /// not defeated and has not submitted. Empty once the game is over.
    /// </summary>
    public static ImmutableArray<string> Awaited(GameSession session)
    {
        GameStanding standing = Standing.Of(session.Current.State);
        if (standing.IsGameOver)
        {
            return [];
        }
        return [.. session.Settings.SeatOrder().Where(x => IsAwaited(x, standing, session.Pending))];
    }

    /// <summary>
    /// Takes the commands of a player for the open turn or says why not. They are checked at
    /// once with <see cref="CommandValidator.Validate(GameState, string, IReadOnlyDictionary{Hexagon, Command})"/>,
    /// which also refuses an unknown player; a defeated player takes no part, whatever it
    /// submits. While the turn is open a player may submit again: the new commands replace the
    /// ones it submitted before, and refused commands leave them as they were. With the last
    /// awaited submission the turn is resolved, from then on nothing of it can be changed.
    /// </summary>
    public static SubmissionResult Submit(GameSession session, string playerId, IReadOnlyDictionary<Hexagon, Command> commands)
    {
        GameState state = session.Current.State;
        GameStanding standing = Standing.Of(state);
        if (standing.IsGameOver)
        {
            return new GameOver();
        }
        if (standing.DefeatedPlayerIds.Contains(playerId))
        {
            return new BrokenRules([new PlayerDefeated(playerId)]);
        }
        ImmutableArray<CommandValidation> validations = [.. CommandValidator.Validate(state, playerId, commands)];
        if (!validations.IsEmpty)
        {
            return new BrokenRules(validations);
        }

        TurnCommands pending = new(session.Pending.ByPlayer.SetItem(playerId, commands.ToImmutableDictionary()));
        if (state.PlayerIds.Any(x => IsAwaited(x, standing, pending)))
        {
            return new Accepted(session with { Pending = pending });
        }
        return new TurnResolved(new GameSession()
        {
            Turns = session.Turns.Add(pending),
            Pending = TurnCommands.Empty,
            Current = TurnResolution.Resolve(state, pending.ByPlayer)
        });
    }

    private static bool IsAwaited(string playerId, GameStanding standing, TurnCommands pending)
    {
        return !standing.DefeatedPlayerIds.Contains(playerId) && !pending.ByPlayer.ContainsKey(playerId);
    }
}
