using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Rules.Model.State.Validation;

namespace Simulturn.Core.Play;

/// <summary>
/// One running game, and the only way to play a turn: every player submits its commands
/// (<see cref="Submit"/>), and the last awaited submission resolves the turn. It collects the
/// submissions and applies no rule itself: the commands are checked by <see cref="CommandValidator"/>
/// and the turn is resolved by <see cref="TurnResolution"/>. Whoever runs the game (a runner of
/// bots, a UI, a server) holds it and sees everything; a player gets its <see cref="View"/> and
/// the answer to its submission. It is not thread-safe: submissions come one after the other.
/// </summary>
public sealed class Game
{
    private ImmutableDictionary<string, ImmutableDictionary<Hexagon, Command>> _submissions = ImmutableDictionary<string, ImmutableDictionary<Hexagon, Command>>.Empty;

    private Game(TurnResult start)
    {
        Last = start;
        Standing = Rules.Engine.Standing.Of(start.State);
    }

    /// <summary>
    /// A new game: the start state of the settings and an empty report, no turn played.
    /// </summary>
    public static Game Start(GameSettings settings)
    {
        return new Game(new TurnResult(new GameState(settings), TurnReport.Empty));
    }

    /// <summary>
    /// The last resolved turn, or the start of the game, with the full state and report.
    /// </summary>
    public TurnResult Last { get; private set; }

    /// <summary>
    /// Who is defeated and whether the game has ended, as of <see cref="Last"/>. Whoever runs a
    /// game asks here; <see cref="Rules.Engine.Standing.Of"/> is for a state without a game.
    /// </summary>
    public GameStanding Standing { get; private set; }

    /// <summary>
    /// The players who still have to submit for the open turn, in seat order: everyone who is
    /// not defeated and has not submitted. Empty once the game is over.
    /// </summary>
    public ImmutableArray<string> Awaited()
    {
        return Awaited(Last.State, Standing, _submissions);
    }

    /// <summary>
    /// What the player sees now: its cut of <see cref="Last"/>, made by <see cref="FogOfWar"/>.
    /// </summary>
    public PlayerGameState View(string playerId)
    {
        return FogOfWar.GetPlayerGameState(Last, playerId);
    }

    /// <summary>
    /// Takes the commands of a player for the open turn or says why not. <paramref name="turn"/>
    /// is the turn of the view the commands were made for. The commands are checked at once with
    /// <see cref="CommandValidator.Validate(GameState, string, IReadOnlyDictionary{Hexagon, Command})"/>,
    /// which also refuses an unknown and a defeated player, whatever it submits.
    /// A player who gives no orders submits empty commands. Taken commands are final. The last
    /// awaited submission resolves the turn, which is <see cref="Last"/> from then on; the answer does
    /// not say so, it is the same for every taken submission. A submission that is not taken, or a
    /// resolution that throws, changes nothing.
    /// </summary>
    public SubmissionAnswer Submit(string playerId, ushort turn, IReadOnlyDictionary<Hexagon, Command> commands)
    {
        GameState state = Last.State;
        if (Standing.IsGameOver)
        {
            return new GameOver();
        }
        if (turn != state.Turn)
        {
            return new WrongTurn(turn, state.Turn);
        }
        if (_submissions.ContainsKey(playerId))
        {
            return new AlreadySubmitted(playerId);
        }
        ImmutableArray<CommandValidation> validations = [.. CommandValidator.Validate(state, playerId, commands)];
        if (!validations.IsEmpty)
        {
            return new Refused(validations);
        }

        var submissions = _submissions.Add(playerId, commands.ToImmutableDictionary());
        if (Awaited(state, Standing, submissions).IsEmpty)
        {
            TurnResult next = TurnResolution.Resolve(state, submissions);
            Standing = Rules.Engine.Standing.Of(next.State);
            Last = next;
            submissions = submissions.Clear();
        }
        _submissions = submissions;
        return new Accepted();
    }

    private static ImmutableArray<string> Awaited(GameState state, GameStanding standing, ImmutableDictionary<string, ImmutableDictionary<Hexagon, Command>> submissions)
    {
        if (standing.IsGameOver)
        {
            return [];
        }
        return [.. state.GameSettings.SeatOrder().Where(x => !standing.DefeatedPlayerIds.Contains(x) && !submissions.ContainsKey(x))];
    }
}
