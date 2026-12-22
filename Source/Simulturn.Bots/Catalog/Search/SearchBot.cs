using Simulturn.Core.Assessment;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Bots.Catalog.Search;

/// <summary>
/// Plays by looking ahead. It keeps the game state as it believes it to be (<see cref="Belief"/>),
/// twice: once with opponents that train every fighting type alike where it does not see what
/// they train, and once with opponents that counter what they can tell of its army
/// (<see cref="Exposure"/>). Every
/// turn it compares plans by playing them out in these states through the turn resolution of the
/// engine (<see cref="PlanSearch"/>). The commands it gives are the first turn of the best plan
/// it found (<see cref="Script"/>). No number of the settings is built in: a price, a duration
/// or an upgrade that changes shows in the games it plays in its head. The engine rolls no dice
/// and neither does the bot, so the same settings give the same play.
/// </summary>
public sealed class SearchBot : IBot
{
    private static readonly IReadOnlyDictionary<Hexagon, Command> _noCommands = ImmutableDictionary<Hexagon, Command>.Empty;
    private static readonly Army _evenMix = new() { Triangle = 1, Circle = 1, Square = 1 };

    private readonly SearchBotOptions _options;
    private Knowledge? _knowledge;
    private Terrain? _terrain;
    private ImmutableArray<Belief> _beliefs = [];
    private PlanSearch? _search;
    private Plan _plan;
    private IReadOnlyDictionary<Hexagon, Command> _lastCommands = _noCommands;
    private int? _scoutLost;
    private Army _shown;

    public SearchBot(SearchBotOptions? options = null)
    {
        _options = options ?? new SearchBotOptions();
        _plan = new Plan() { Decoy = _options.Decoy };
    }

    public IReadOnlyDictionary<Hexagon, Command> GetCommands(PlayerGameState view)
    {
        Knowledge knowledge = Knowledge.After(_knowledge, view);
        _knowledge = knowledge;
        if (Standing.IsDefeated(view.PlayerState))
        {
            return _noCommands;
        }

        Terrain terrain = _terrain ??= new Terrain(view.GameSettings);
        if (_beliefs.IsEmpty)
        {
            Plan assumed = new() { Mix = _evenMix, EveryBuilding = true };
            _beliefs = [new Belief(terrain, view, knowledge, assumed), new Belief(terrain, view, knowledge, assumed)];
        }
        else
        {
            foreach (Belief belief in _beliefs)
            {
                belief.Advance(view, knowledge, _lastCommands);
            }
        }
        foreach (FightReport fight in view.Report.Fights.Values)
        {
            if (fight.Armies.TryGetValue(view.PlayerId, out Army fought) && fight.Armies.Keys.Any(x => x != view.PlayerId && x != Neutral.Id))
            {
                _shown = (fought - fight.Losses.GetValueOrDefault(view.PlayerId)) with { Dot = 0 };
            }
        }
        _beliefs[1].Expect(Exposure.Feared(view.PlayerState, _shown, _plan));
        _search ??= new PlanSearch(terrain, view.PlayerId, _options);

        Plan plan = _search.Best(_beliefs, WithScout(terrain, view, _plan), _shown);
        Script script = new(terrain, view.PlayerId, plan);
        Dictionary<Hexagon, Command> commands = script.Commands(_beliefs[0].State, [.. _beliefs.Skip(1).Select(x => x.State)]);
        _plan = script.Continued();
        _lastCommands = commands;
        return commands;
    }

    /// <summary>
    /// The plan with a new scout once the last one is gone and the pause after it is over: a dot
    /// of the hexagon with the most dots, if those are at least half the harvesters there.
    /// </summary>
    private Plan WithScout(Terrain terrain, PlayerGameState view, Plan plan)
    {
        if (!_options.Scout)
        {
            return plan;
        }
        PlayerState player = view.PlayerState;
        if (plan.Scout is Hexagon position)
        {
            if (player.Armies.GetValueOrDefault(position).Dot > 0)
            {
                return plan;
            }
            _scoutLost = view.Turn;
            plan = plan with { Scout = null };
        }
        if (_scoutLost is int lost && view.Turn < lost + _options.ScoutPause)
        {
            return plan;
        }
        if (ScoutPost(terrain, view.PlayerId) is not Hexagon post)
        {
            return plan;
        }
        Hexagon? origin = null;
        foreach (Hexagon hexagon in player.Armies.Keys.Order())
        {
            int dots = player.Armies[hexagon].Dot;
            if (dots >= Math.Max(2, Harvest.Capacity(view.GameSettings, hexagon).Dot / 2) &&
                (origin is not Hexagon known || dots > player.Armies[known].Dot))
            {
                origin = hexagon;
            }
        }
        return origin is null ? plan : plan with { Scout = origin, ScoutPost = post };
    }

    /// <summary>
    /// The hexagon to watch the nearest opponent from: one from which its buildings on its
    /// start hexagon are seen but not the units there, so that it is not seen from there either;
    /// the one nearest to the own start hexagon.
    /// </summary>
    private static Hexagon? ScoutPost(Terrain terrain, string playerId)
    {
        Hexagon home = terrain.Homes[playerId];
        Hexagon? watched = null;
        foreach (string opponent in terrain.Players)
        {
            if (opponent != playerId && (watched is not Hexagon known || home.DistanceTo(terrain.Homes[opponent]) < home.DistanceTo(known)))
            {
                watched = terrain.Homes[opponent];
            }
        }
        if (watched is not Hexagon target)
        {
            return null;
        }
        Hexagon? post = null;
        foreach (Hexagon hexagon in terrain.Hexagons)
        {
            if (hexagon != target &&
                terrain.SeesBuildings(hexagon.DistanceTo(target)) &&
                !terrain.SeesUnits(hexagon.DistanceTo(target)) &&
                (post is not Hexagon known || home.DistanceTo(hexagon) < home.DistanceTo(known)))
            {
                post = hexagon;
            }
        }
        return post;
    }
}
