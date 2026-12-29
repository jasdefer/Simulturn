using Simulturn.Core.Assessment;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Bots.Catalog.Search;

/// <summary>
/// An opponent as the player imagines it: it plays by the strategy of the player and looks ahead
/// like it, but it sees only what its own units see. The player takes the state it believes in for
/// the true one and shows the opponent its cut of it, turn after turn; from that the opponent
/// believes in a state of its own. So it is not taken to know what it cannot know, above all
/// which types of units the player trains.
/// </summary>
internal sealed class ImaginedOpponent(string playerId, Strategy strategy, int horizon)
{
    /// <summary>
    /// The turns it goes on with the type its strategy trains now, before it can have learned what the player trains.
    /// </summary>
    private const int TrainingTurns = 6;

    private readonly Intent _plain = new(strategy);
    private Knowledge? _knowledge;
    private GameState? _belief;
    private Intent? _choice;

    /// <summary>
    /// How the opponent goes on after the last turn it has seen.
    /// </summary>
    public Intent Intent { get; private set; } = new(strategy);

    /// <summary>
    /// What the opponent orders after the last turn it has seen.
    /// </summary>
    public IReadOnlyDictionary<Hexagon, Command> Orders()
    {
        return _belief is null ? ImmutableDictionary<Hexagon, Command>.Empty : Steward.Orders(_belief, playerId, _choice ?? _plain);
    }

    /// <summary>
    /// The opponent sees the turn as the player believes it went, and makes up its mind.
    /// </summary>
    /// <param name="believed">The state the player believes in.</param>
    /// <param name="report">What the player knows of the turn. Whoever fought the player knows the same of the fight.</param>
    public void See(GameState believed, PlayerTurnReport report)
    {
        if (Standing.IsDefeated(believed.PlayerStates[playerId]))
        {
            _belief = null;
            _choice = null;
            Intent = _plain;
            return;
        }
        TurnReport shared = new() { Fights = report.Fights, Destructions = report.Destructions, Defeats = report.Defeats };
        PlayerGameState view = FogOfWar.GetPlayerGameState(new TurnResult(believed, shared), playerId);
        _knowledge = Knowledge.After(_knowledge, view);
        _belief = Belief.After(_belief, view, _knowledge, (state, id) => Steward.Orders(state, id, _plain));
        ImmutableDictionary<string, Intent> others = view.PlayerIds.Where(x => x != playerId).ToImmutableDictionary(x => x, _ => _plain);
        _choice = Lookahead.Best(_belief, playerId, _plain, _choice?.Next(), [others], horizon);
        Intent = _choice.Training is null
            ? _choice with { Training = (Steward.TypeToTrain(_belief, playerId, strategy), TrainingTurns) }
            : _choice;
    }
}
