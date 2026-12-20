using Simulturn.Core.Engine;
using Simulturn.Core.Model;
using Simulturn.Core.Model.Commands;
using Simulturn.Core.Model.State;
using Simulturn.Core.Play;

namespace Simulturn.Games;

/// <summary>
/// Holds one running game. Whoever plays on a seat asks here for its view and submits its
/// commands here, and never gets hold of the full state. The coordinator applies no rule: a
/// turn is played by <see cref="Game.Submit"/>, it only keeps the turn that comes back.
/// Submissions may arrive at the same time; a submission that fails changes nothing.
/// </summary>
public sealed class Coordinator(GameSettings settings)
{
    private readonly Lock _gate = new();
    private OpenTurn _open = Game.Open(Game.Start(settings));

    /// <summary>
    /// What the player sees now: the state after the last resolved turn and its report.
    /// </summary>
    public PlayerGameState View(string playerId)
    {
        return FogOfWar.GetPlayerGameState(Current().Last, playerId);
    }

    /// <summary>
    /// The players who still have to submit for the open turn, see <see cref="Game.Awaited"/>.
    /// </summary>
    public ImmutableArray<string> Awaited()
    {
        return Game.Awaited(Current());
    }

    /// <summary>
    /// Submits the commands of a player for the turn of its view, see <see cref="Game.Submit"/>.
    /// </summary>
    public SubmissionAnswer Submit(string playerId, ushort turn, IReadOnlyDictionary<Hexagon, Command> commands)
    {
        lock (_gate)
        {
            SubmissionResult result = Game.Submit(_open, playerId, turn, commands);
            _open = result.Turn;
            return result.Answer;
        }
    }

    private OpenTurn Current()
    {
        lock (_gate)
        {
            return _open;
        }
    }
}
