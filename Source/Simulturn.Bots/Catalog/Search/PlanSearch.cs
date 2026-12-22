using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Bots.Catalog.Search;

/// <summary>
/// Looks for the best plan of a player. It starts from the plan the player follows and changes
/// one thing at a time (where the units of a hexagon go, where the others gather, the mix, the
/// research, what the matter goes to, whether to expand), keeps a change that is better and goes
/// on until nothing is better or the playouts are used up. A plan is worth what is left after it
/// was played out (<see cref="Playout"/>, <see cref="Evaluation"/>): in every state the player
/// takes for possible against the reply of the opponents that is worst for it, and the mean
/// over these states.
/// </summary>
internal sealed class PlanSearch
{
    private static readonly ImmutableArray<Army> _mixes = Mixes();
    private static readonly ImmutableArray<Effort> _efforts = [.. Enum.GetValues<Effort>()];

    private readonly Terrain _terrain;
    private readonly GameSettings _settings;
    private readonly string _playerId;
    private readonly SearchBotOptions _options;
    private readonly Dictionary<string, double> _values = [];
    private readonly List<List<Case>> _worlds = [];
    private GameState _state = null!;
    private int _playouts;
    private Army _shown;

    public PlanSearch(Terrain terrain, string playerId, SearchBotOptions options)
    {
        _terrain = terrain;
        _settings = terrain.Settings;
        _playerId = playerId;
        _options = options;
    }

    /// <summary>
    /// The best plan found for the player, starting from the plan it follows. The beliefs are
    /// the game states the player takes for possible; its own part is the same in all of them.
    /// </summary>
    /// <param name="shown">The fighting units the player kept in its last fight with an opponent.</param>
    public Plan Best(IReadOnlyList<Belief> beliefs, Plan incumbent, Army shown)
    {
        _state = beliefs[0].State;
        _shown = shown;
        _values.Clear();
        _playouts = 0;
        ReadCases(beliefs);

        Plan best = incumbent;
        double bestValue = Value(best);
        foreach (Plan standard in Standards(incumbent))
        {
            double value = Value(standard);
            if (value > bestValue + _options.Margin)
            {
                best = standard;
                bestValue = value;
            }
        }
        bool improved = true;
        while (improved && _playouts < _options.Playouts)
        {
            improved = false;
            foreach (Func<Plan, IEnumerable<Plan>> variations in Dimensions())
            {
                foreach (Plan candidate in variations(best).ToList())
                {
                    if (_playouts >= _options.Playouts)
                    {
                        break;
                    }
                    double value = Value(candidate);
                    if (value > bestValue + _options.Margin)
                    {
                        best = candidate;
                        bestValue = value;
                        improved = true;
                    }
                }
            }
        }
        return best;
    }

    /// <summary>
    /// Plans that differ from the one the player follows in several things at once, which the
    /// search would not find by changing one thing at a time: grow, hold with everything at
    /// home, and attack with everything.
    /// </summary>
    private IEnumerable<Plan> Standards(Plan incumbent)
    {
        PlayerState player = _state.PlayerStates[_playerId];
        yield return incumbent with { Effort = Effort.Both, Expand = true, Marches = [] };
        yield return incumbent with { Effort = Effort.Army, Marches = [], Rally = Valuable(player, 1).Select(x => (Hexagon?)x).FirstOrDefault() };
        Plan attack = incumbent with { Effort = Effort.Army, Marches = [] };
        bool attacks = false;
        foreach (Hexagon stack in Stacks(player))
        {
            if (_terrain.Hexagons.Where(HasOpponentBuildings).OrderBy(stack.DistanceTo).Select(x => (Hexagon?)x).FirstOrDefault() is Hexagon target)
            {
                attack = attack.WithMarch(stack, new March(stack, target, 0, Raze: true));
                attacks = true;
            }
        }
        if (attacks)
        {
            yield return attack;
        }
    }

    /// <summary>
    /// What the plan is worth: in every believed state the opponents give the reply that is
    /// worst for the plan, and the states count the same.
    /// </summary>
    private double Value(Plan plan)
    {
        string key = plan.Key();
        if (_values.TryGetValue(key, out double known))
        {
            return known;
        }
        double sum = 0;
        Army feared = Exposure.Feared(_state.PlayerStates[_playerId], _shown, plan);
        for (int index = 0; index < _worlds.Count; index++)
        {
            List<Case> world = _worlds[index];
            double worst = double.MaxValue;
            foreach (Case reply in world)
            {
                Dictionary<string, Script> scripts = [];
                foreach (string playerId in _terrain.Players)
                {
                    // In the first state the opponents train as they are seen to, in the others they counter the plan.
                    Plan played = playerId == _playerId ? plan : index == 0 ? reply.Reply[playerId] : reply.Reply[playerId] with { Mix = feared };
                    scripts.Add(playerId, new Script(_terrain, playerId, played));
                }
                (GameState end, int turns) = Playout.Run(reply.State, scripts, _options.Horizon);
                _playouts++;
                worst = Math.Min(worst, Evaluation.Of(_settings, end, _playerId, turns));
            }
            sum += worst;
        }
        double value = sum / _worlds.Count;
        _values.Add(key, value);
        return value;
    }

    /// <summary>
    /// Every case a plan is played out in: a believed state and what the opponents do in it.
    /// They go on as they are believed to, or they go for a hexagon of the player with every
    /// fighting unit they have: for the most valuable one now or half the horizon later, or for
    /// the second most valuable one now.
    /// </summary>
    private void ReadCases(IReadOnlyList<Belief> beliefs)
    {
        _worlds.Clear();
        List<Hexagon> prizes = Valuable(_state.PlayerStates[_playerId], 2);
        foreach (Belief belief in beliefs)
        {
            List<Case> world = [new Case(belief.State, Replies(belief, null, 0))];
            if (prizes.Count > 0 && _terrain.Players.Any(x => x != _playerId && Stacks(belief.State.PlayerStates[x]).Count > 0))
            {
                world.Add(new Case(belief.State, Replies(belief, prizes[0], 0)));
                if (prizes.Count > 1)
                {
                    world.Add(new Case(belief.State, Replies(belief, prizes[1], 0)));
                }
            }
            if (prizes.Count > 0)
            {
                world.Add(new Case(belief.State, Replies(belief, prizes[0], _options.Horizon / 2)));
            }
            _worlds.Add(world);
        }
    }

    private Dictionary<string, Plan> Replies(Belief belief, Hexagon? target, int delay)
    {
        Dictionary<string, Plan> replies = [];
        foreach (string playerId in _terrain.Players)
        {
            if (playerId == _playerId)
            {
                continue;
            }
            Plan reply = belief.PlanOf(playerId);
            if (target is Hexagon prize)
            {
                List<Hexagon> stacks = Stacks(belief.State.PlayerStates[playerId]);
                if (delay > 0 && stacks.Count == 0)
                {
                    // The units it trains until then leave from its home.
                    stacks.Add(_terrain.Homes[playerId]);
                }
                foreach (Hexagon hexagon in stacks)
                {
                    reply = reply.WithMarch(hexagon, new March(hexagon, prize, delay, Raze: true));
                }
            }
            replies.Add(playerId, reply);
        }
        return replies;
    }

    private sealed record Case(GameState State, Dictionary<string, Plan> Reply);

    private IEnumerable<Func<Plan, IEnumerable<Plan>>> Dimensions()
    {
        PlayerState player = _state.PlayerStates[_playerId];
        foreach (Hexagon stack in Stacks(player))
        {
            ImmutableArray<March?> marches = Marches(stack);
            yield return plan => marches.Where(x => x != plan.MarchFrom(stack)).Select(x => plan.WithMarch(stack, x));
        }
        yield return plan => _efforts.Where(x => x != plan.Effort).Select(x => plan with { Effort = x });
        yield return plan => _mixes.Where(x => x != plan.Mix).Select(x => plan with { Mix = x });
        yield return plan => [plan with { Expand = !plan.Expand }];
        ImmutableArray<Hexagon?> rallies = [null, .. Valuable(player, 4).Select(x => (Hexagon?)x)];
        yield return plan => rallies.Where(x => x != plan.Rally).Select(x => plan with { Rally = x });
        ImmutableArray<Upgrade?> researches = Researches(player);
        yield return plan => researches.Where(x => x != plan.Research).Select(x => plan with { Research = x });
    }

    /// <summary>
    /// Where the fighting units of a hexagon may go: nowhere, to the buildings of an opponent now
    /// or some turns later, to a neutral army on a hexagon worth a plane, or to units of an
    /// opponent nearby.
    /// </summary>
    private ImmutableArray<March?> Marches(Hexagon stack)
    {
        var marches = ImmutableArray.CreateBuilder<March?>();
        marches.Add(null);
        HashSet<Hexagon> targets = [stack];
        int plane = Costs.Construction(_settings, Building.Plane).Matter;
        List<Hexagon> byDistance = [.. _terrain.Hexagons.OrderBy(stack.DistanceTo)];

        int buildings = 0;
        foreach (Hexagon hexagon in byDistance)
        {
            if (buildings < 3 && HasOpponentBuildings(hexagon))
            {
                targets.Add(hexagon);
                marches.Add(new March(stack, hexagon, 0, Raze: true));
                if (buildings == 0)
                {
                    foreach (int delay in _options.Delays)
                    {
                        marches.Add(new March(stack, hexagon, delay, Raze: true));
                    }
                }
                buildings++;
            }
        }
        int guards = 0;
        foreach (Hexagon hexagon in byDistance)
        {
            if (guards < 2 &&
                _state.NeutralArmies.ContainsKey(hexagon) &&
                _settings.HexagonSettings[hexagon].IsBuildable &&
                _state.RemainingMatter.GetValueOrDefault(hexagon) > plane &&
                targets.Add(hexagon))
            {
                marches.Add(new March(stack, hexagon, 0, Raze: false));
                guards++;
            }
        }
        int armies = 0;
        foreach (Hexagon hexagon in byDistance)
        {
            if (armies < 2 && stack.DistanceTo(hexagon) <= 2 && HasOpponentUnits(hexagon) && targets.Add(hexagon))
            {
                marches.Add(new March(stack, hexagon, 0, Raze: false));
                armies++;
            }
        }
        return marches.ToImmutable();
    }

    /// <summary>
    /// The upgrades the player can still research somewhere on the map, and none.
    /// </summary>
    private ImmutableArray<Upgrade?> Researches(PlayerState player)
    {
        var researches = ImmutableArray.CreateBuilder<Upgrade?>();
        researches.Add(null);
        foreach (Upgrade upgrade in _terrain.ResearchHexagons.SelectMany(x => _settings.HexagonSettings[x].ResearchableUpgrades).Distinct().Order())
        {
            if (_settings.NextUpgradeLevel(upgrade, player.UpgradeLevels.GetValueOrDefault(upgrade)) is not null)
            {
                researches.Add(upgrade);
            }
        }
        return researches.ToImmutable();
    }

    /// <summary>
    /// The hexagons with fighting units of the player, in their order.
    /// </summary>
    private static List<Hexagon> Stacks(PlayerState player)
    {
        return [.. player.Armies.Where(x => !(x.Value with { Dot = 0 }).IsEmpty).Select(x => x.Key).Order()];
    }

    /// <summary>
    /// The hexagons with buildings of the player, the most valuable first.
    /// </summary>
    private List<Hexagon> Valuable(PlayerState player, int count)
    {
        return [.. player.Compounds
            .Where(x => !x.Value.IsEmpty)
            .OrderByDescending(x => Costs.Construction(_settings, x.Value).Matter + Costs.Training(_settings, player.Armies.GetValueOrDefault(x.Key)).Matter)
            .ThenBy(x => x.Key)
            .Select(x => x.Key)
            .Take(count)];
    }

    private bool HasOpponentBuildings(Hexagon hexagon)
    {
        return _state.PlayerStates.Any(x => x.Key != _playerId && x.Value.Compounds.TryGetValue(hexagon, out Compound compound) && !compound.IsEmpty);
    }

    private bool HasOpponentUnits(Hexagon hexagon)
    {
        return _state.PlayerStates.Any(x => x.Key != _playerId && x.Value.Armies.TryGetValue(hexagon, out Army army) && !army.IsEmpty);
    }

    /// <summary>
    /// Every fighting type alone, every pair and all of them, each in equal parts.
    /// </summary>
    private static ImmutableArray<Army> Mixes()
    {
        ImmutableArray<Unit> units = Combat.CounteringUnits;
        var mixes = ImmutableArray.CreateBuilder<Army>();
        for (int set = 1; set < 1 << units.Length; set++)
        {
            Army mix = Army.Empty;
            for (int index = 0; index < units.Length; index++)
            {
                if ((set & (1 << index)) != 0)
                {
                    mix = mix.AddUnit(units[index], 1);
                }
            }
            mixes.Add(mix);
        }
        return mixes.ToImmutable();
    }
}
