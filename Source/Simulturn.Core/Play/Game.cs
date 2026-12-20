using Simulturn.Core.Engine;
using Simulturn.Core.Model;
using Simulturn.Core.Model.Commands;
using Simulturn.Core.Model.Report;
using Simulturn.Core.Model.State;
using Simulturn.Core.Model.State.Validation;

namespace Simulturn.Core.Play;

/// <summary>
/// The steps of running a game, for whoever holds the full state: a server, a hot seat client,
/// a runner of bots. A turn is played in one way only: every player submits its commands
/// (<see cref="Submit"/>), and the last submission resolves it. Nothing is kept here. The state
/// of a turn follows from the settings and the commands of all turns before it, so a game is
/// stored by storing its commands.
/// </summary>
public static class Game
{
    /// <summary>
    /// The start of a game: the start state of the settings and an empty report. Hand every
    /// player its view with <see cref="FogOfWar.GetPlayerGameState(TurnResult, string)"/>.
    /// </summary>
    public static TurnResult Start(GameSettings settings)
    {
        return new TurnResult(new GameState(settings), TurnReport.Empty);
    }

    /// <summary>
    /// The turn after the given one, with no submission yet.
    /// </summary>
    public static OpenTurn Open(TurnResult last)
    {
        return new OpenTurn() { Last = last, Submissions = ImmutableDictionary<string, ImmutableDictionary<Hexagon, Command>>.Empty };
    }

    /// <summary>
    /// The players who still have to submit for the open turn, in seat order: everyone who is
    /// not defeated and has not submitted. Empty once the game is over.
    /// </summary>
    public static ImmutableArray<string> Awaited(OpenTurn open)
    {
        GameStanding standing = Standing.Of(open.State);
        if (standing.IsGameOver)
        {
            return [];
        }
        return [.. open.State.GameSettings.SeatOrder().Where(x => IsAwaited(x, standing, open.Submissions))];
    }

    /// <summary>
    /// Takes the commands of a player for the open turn or says why not. <paramref name="turn"/>
    /// is the turn of the view the commands were made for. The commands are checked at once with
    /// <see cref="CommandValidator.Validate(GameState, string, IReadOnlyDictionary{Hexagon, Command})"/>,
    /// which also refuses an unknown player; a defeated player takes no part, whatever it submits.
    /// A player who gives no orders submits empty commands. Taken commands are final. The last
    /// awaited submission resolves the turn with <see cref="TurnResolution.Resolve"/>: the result
    /// is <see cref="OpenTurn.Last"/> of the turn that comes back, and whether the game has ended
    /// tells <see cref="Standing.Of"/>.
    /// </summary>
    public static SubmissionResult Submit(OpenTurn open, string playerId, ushort turn, IReadOnlyDictionary<Hexagon, Command> commands)
    {
        GameState state = open.State;
        GameStanding standing = Standing.Of(state);
        if (standing.IsGameOver)
        {
            return new SubmissionResult(open, new GameOver());
        }
        if (turn != state.Turn)
        {
            return new SubmissionResult(open, new WrongTurn(turn, state.Turn));
        }
        if (standing.DefeatedPlayerIds.Contains(playerId))
        {
            return new SubmissionResult(open, new Refused([new PlayerDefeated(playerId)]));
        }
        if (open.Submissions.ContainsKey(playerId))
        {
            return new SubmissionResult(open, new AlreadySubmitted(playerId));
        }
        ImmutableArray<CommandValidation> validations = [.. CommandValidator.Validate(state, playerId, commands)];
        if (!validations.IsEmpty)
        {
            return new SubmissionResult(open, new Refused(validations));
        }

        var submissions = open.Submissions.Add(playerId, commands.ToImmutableDictionary());
        if (state.PlayerIds.Any(x => IsAwaited(x, standing, submissions)))
        {
            return new SubmissionResult(open with { Submissions = submissions }, new Accepted());
        }
        return new SubmissionResult(Open(TurnResolution.Resolve(state, submissions)), new TurnResolved());
    }

    private static bool IsAwaited(string playerId, GameStanding standing, ImmutableDictionary<string, ImmutableDictionary<Hexagon, Command>> submissions)
    {
        return !standing.DefeatedPlayerIds.Contains(playerId) && !submissions.ContainsKey(playerId);
    }
}
