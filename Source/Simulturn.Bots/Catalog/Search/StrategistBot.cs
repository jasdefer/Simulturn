using Simulturn.Core.Assessment;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Bots.Catalog.Search;

/// <summary>
/// Plays by a strategy whose numbers the lab has learned (<see cref="LearnedStrategies"/>), and
/// looks ahead where a fixed rule decides badly (<see cref="Lookahead"/>).
/// <para>
/// It takes its opponents for as good as itself: they play by the same strategy and look ahead
/// too, but only from what they can know (<see cref="ImaginedOpponent"/>). From the state it
/// believes in (<see cref="Belief"/>) it plays its own ways against what they would do and against
/// what would hurt it most. It does the first turn of what comes out best and decides anew in the
/// next. It rolls no dice.
/// </para>
/// </summary>
public sealed class StrategistBot : IBot
{
    private readonly StrategistBotOptions _options;
    private readonly Dictionary<string, ImaginedOpponent> _opponents = [];
    private Knowledge? _knowledge;
    private GameState? _belief;
    private Intent? _intent;

    public StrategistBot(StrategistBotOptions? options = null)
    {
        _options = options ?? new StrategistBotOptions();
    }

    public IReadOnlyDictionary<Hexagon, Command> GetCommands(PlayerGameState view)
    {
        _knowledge = Knowledge.After(_knowledge, view);
        if (Standing.IsDefeated(view.PlayerState))
        {
            return ImmutableDictionary<Hexagon, Command>.Empty;
        }
        Intent plain = new(_options.Strategy ?? LearnedStrategies.For(view.GameSettings));
        _belief = Belief.After(_belief, view, _knowledge,
            (state, id) => _opponents.TryGetValue(id, out ImaginedOpponent? opponent) ? opponent.Orders() : Steward.Orders(state, id, plain));
        _intent = _options.Horizon > 0 ? LookAhead(view, _belief, plain) : plain;
        return Steward.Orders(_belief, view.PlayerId, _intent).ToImmutableDictionary();
    }

    private Intent LookAhead(PlayerGameState view, GameState belief, Intent plain)
    {
        foreach (string id in view.PlayerIds.Where(x => x != view.PlayerId))
        {
            if (!_opponents.TryGetValue(id, out ImaginedOpponent? opponent))
            {
                opponent = new ImaginedOpponent(id, plain.Strategy, _options.Horizon);
                _opponents.Add(id, opponent);
            }
            opponent.See(belief, view.Report);
        }
        ImmutableDictionary<string, Intent> reply = _opponents.ToImmutableDictionary(x => x.Key, x => x.Value.Intent);
        ImmutableArray<ImmutableDictionary<string, Intent>> replies = Lookahead.WithThreats(belief, view.PlayerId, plain, reply, _options.Horizon);
        return Lookahead.Best(belief, view.PlayerId, plain, _intent?.Next(), replies, _options.Horizon);
    }
}
