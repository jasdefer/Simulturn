using Simulturn.Core.Assessment;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Extensions;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Bots.Catalog.Search;

/// <summary>
/// The full game state a player believes in. The start is known to everybody. From then on the
/// engine lets every opponent play a turn as the player imagines it, and whatever the player sees
/// replaces what was imagined. The books of an opponent stay balanced: the matter
/// that is gone from the map was harvested, so units that show up without being expected were
/// paid with matter the opponent was believed to hold, and matter it cannot have kept became units.
/// </summary>
internal static class Belief
{
    /// <summary>
    /// The believed state of the turn of the view.
    /// </summary>
    /// <param name="previous">What was believed the turn before, null at the start of the game.</param>
    /// <param name="orders">What an opponent orders in a believed state, by its player id.</param>
    /// <param name="trustsFights">
    /// Whether the fighting units an opponent kept in its last fight are certain. If the books do not
    /// balance, dots nobody has seen are struck off then. Otherwise any fighting unit out of sight is.
    /// </param>
    public static GameState After(GameState? previous, PlayerGameState view, Knowledge knowledge,
        Func<GameState, string, IReadOnlyDictionary<Hexagon, Command>> orders, bool trustsFights = true)
    {
        GameSettings settings = view.GameSettings;
        GameState imagined = previous is null || previous.Turn + 1 != view.Turn
            ? new GameState(settings)
            : Imagine(previous, view.PlayerId, orders);
        var players = ImmutableDictionary.CreateBuilder<string, PlayerState>();
        players.Add(view.PlayerId, view.PlayerState);
        var matter = imagined.RemainingMatter.ToBuilder();
        foreach (string opponent in imagined.PlayerIds.Where(x => x != view.PlayerId))
        {
            players.Add(opponent, new Correction(settings, view, knowledge, opponent, imagined, trustsFights).Apply());
        }
        foreach ((Hexagon hexagon, HexagonObservation observation) in view.Observations)
        {
            if (observation.RemainingMatter is int remaining)
            {
                matter[hexagon] = remaining;
            }
        }
        return imagined with
        {
            Turn = view.Turn,
            PlayerStates = players.ToImmutable(),
            RemainingMatter = matter.ToImmutable(),
            NeutralArmies = Guards(settings, knowledge, view, imagined)
        };
    }

    /// <summary>
    /// The believed state with the fighting units of the opponents out of another mold: the same
    /// numbers in the same places, leaning towards the counter of the own army, or in equal parts.
    /// </summary>
    public static GameState Recomposed(GameState belief, string playerId, bool counter)
    {
        Army own = belief.PlayerStates[playerId].Armies.Values.Sum() with { Dot = 0 };
        Unit most = Combat.CounteringUnits.MaxBy(x => own[x]);
        Unit answer = Combat.CounteredBy(most) ?? most;
        ImmutableDictionary<string, PlayerState> players = belief.PlayerStates;
        foreach ((string id, PlayerState player) in belief.PlayerStates)
        {
            if (id == playerId)
            {
                continue;
            }
            int turn = 0;
            var armies = player.Armies.ToBuilder();
            foreach (Hexagon hexagon in player.Armies.Keys.Order())
            {
                armies[hexagon] = Recast(player.Armies[hexagon]);
            }
            players = players.SetItem(id, player with { Armies = armies.ToImmutable() });

            Army Recast(Army army)
            {
                Army cast = new() { Dot = army.Dot };
                for (int i = army.Total - army.Dot; i > 0; i--)
                {
                    turn++;
                    cast = cast.AddUnit(counter && turn % 3 != 0 ? answer : Combat.CounteringUnits[turn % Combat.CounteringUnits.Length], 1);
                }
                return cast;
            }
        }
        return belief with { PlayerStates = players };
    }

    /// <summary>
    /// One turn of the opponents alone: the own player is taken off the map, so that no fight is
    /// imagined. The fights that really happened are in the report of the view.
    /// </summary>
    private static GameState Imagine(GameState state, string playerId, Func<GameState, string, IReadOnlyDictionary<Hexagon, Command>> orders)
    {
        Dictionary<string, IReadOnlyDictionary<Hexagon, Command>> commands = [];
        foreach (string id in state.PlayerIds)
        {
            commands.Add(id, id == playerId ? ImmutableDictionary<Hexagon, Command>.Empty : orders(state, id));
        }
        PlayerState absent = state.PlayerStates[playerId] with
        {
            Armies = ImmutableDictionary<Hexagon, Army>.Empty,
            Compounds = ImmutableDictionary<Hexagon, Compound>.Empty,
            Trainings = ImmutableDictionary<TurnHexagon, Army>.Empty,
            Constructions = ImmutableDictionary<TurnHexagon, Compound>.Empty,
            Researches = ImmutableDictionary<Hexagon, Research>.Empty
        };
        GameState alone = state with { PlayerStates = state.PlayerStates.SetItem(playerId, absent) };
        return TurnResolution.Resolve(alone, commands).State;
    }

    /// <summary>
    /// The neutral armies: what is in sight is known, out of sight an opponent may have beaten them.
    /// </summary>
    private static ImmutableDictionary<Hexagon, Army> Guards(GameSettings settings, Knowledge knowledge, PlayerGameState view, GameState imagined)
    {
        var guards = ImmutableDictionary.CreateBuilder<Hexagon, Army>();
        foreach ((Hexagon hexagon, HexagonSettings hexagonSettings) in settings.HexagonSettings)
        {
            Army start = hexagonSettings.NeutralArmy;
            if (start.IsEmpty)
            {
                continue;
            }
            int units = knowledge.Units(hexagon).Value.GetValueOrDefault(Neutral.Id);
            Army left = units >= start.Total ? start : start.ScaleToTotal((double)units / start.Total, units);
            if (view.Observations.GetValueOrDefault(hexagon)?.Visibility < FogOfWar.UnitObservationThreshold || !view.Observations.ContainsKey(hexagon))
            {
                left = Army.Min(left, imagined.NeutralArmies.GetValueOrDefault(hexagon));
            }
            if (!left.IsEmpty)
            {
                guards.Add(hexagon, left);
            }
        }
        return guards.ToImmutable();
    }

    /// <summary>
    /// Brings what was imagined of one opponent in line with what the player saw.
    /// </summary>
    private sealed class Correction
    {
        private readonly GameSettings _settings;
        private readonly PlayerGameState _view;
        private readonly Knowledge _knowledge;
        private readonly string _opponent;
        private readonly GameState _imagined;
        private readonly PlayerState _before;
        private readonly bool _trustsFights;
        private readonly Dictionary<Hexagon, Army> _armies;
        private readonly Dictionary<Hexagon, Compound> _compounds;
        private readonly Dictionary<TurnHexagon, Army> _trainings;
        private readonly Dictionary<TurnHexagon, Compound> _constructions;
        private readonly HashSet<Hexagon> _settled = [];
        private int _matter;

        public Correction(GameSettings settings, PlayerGameState view, Knowledge knowledge, string opponent, GameState imagined, bool trustsFights)
        {
            _trustsFights = trustsFights;
            _settings = settings;
            _view = view;
            _knowledge = knowledge;
            _opponent = opponent;
            _imagined = imagined;
            _before = imagined.PlayerStates[opponent];
            _armies = new Dictionary<Hexagon, Army>(_before.Armies);
            _compounds = new Dictionary<Hexagon, Compound>(_before.Compounds);
            _trainings = new Dictionary<TurnHexagon, Army>(_before.Trainings);
            _constructions = new Dictionary<TurnHexagon, Compound>(_before.Constructions);
            _matter = _before.Matter;
        }

        public PlayerState Apply()
        {
            CountHarvest();
            SeeBuildings();
            Retype();
            SettleFights();
            SeeGuards();
            SeeUnits();
            BalanceBooks();
            ImmutableDictionary<Upgrade, byte> upgrades = _before.UpgradeLevels;
            foreach ((Upgrade upgrade, byte level) in _knowledge.UpgradesOf(_opponent))
            {
                if (upgrades.GetValueOrDefault(upgrade) < level)
                {
                    upgrades = upgrades.SetItem(upgrade, level);
                }
            }
            ImmutableDictionary<Hexagon, Army> armies = _armies.Where(x => !x.Value.IsEmpty).ToImmutableDictionary();
            ImmutableDictionary<Hexagon, Compound> compounds = _compounds.Where(x => !x.Value.IsEmpty).ToImmutableDictionary();
            ImmutableDictionary<TurnHexagon, Army> trainings = _trainings.Where(x => !x.Value.IsEmpty).ToImmutableDictionary();
            return _before with
            {
                // Below zero is a debt: units that were there before they can have been paid.
                Matter = _matter,
                Armies = armies,
                Compounds = compounds,
                Trainings = trainings,
                Constructions = _constructions.Where(x => !x.Value.IsEmpty).ToImmutableDictionary(),
                Researches = _before.Researches
                    .Where(x => armies.GetValueOrDefault(x.Key).Dot > 0 && _settings.NextUpgradeLevel(x.Value.Upgrade, upgrades.GetValueOrDefault(x.Value.Upgrade)) is not null)
                    .ToImmutableDictionary(),
                UpgradeLevels = upgrades,
                AvailableSpace = Occupancy.AvailableSpace(_settings, upgrades, compounds.Values),
                UsedSpace = Occupancy.UsedSpace(_settings, armies.Values, trainings.Values)
            };
        }

        private HexagonObservation? Seen(Hexagon hexagon) => _view.Observations.GetValueOrDefault(hexagon);

        private bool SeesUnits(Hexagon hexagon) => Seen(hexagon)?.Visibility >= FogOfWar.UnitObservationThreshold;

        private bool SeesBuildings(Hexagon hexagon) => Seen(hexagon)?.Visibility >= FogOfWar.StaticObservationThreshold;

        /// <summary>
        /// Matter missing on a hexagon of the opponent was harvested by it, matter still there was not.
        /// </summary>
        private void CountHarvest()
        {
            foreach ((Hexagon hexagon, HexagonObservation observation) in _view.Observations)
            {
                if (observation.RemainingMatter is int remaining &&
                    !_view.PlayerState.Compounds.ContainsKey(hexagon) &&
                    !_view.Report.Activity.Incomes.ContainsKey(hexagon) &&
                    (observation.OpponentCompounds.ContainsKey(_opponent) || _compounds.ContainsKey(hexagon)))
                {
                    _matter += _imagined.RemainingMatter.GetValueOrDefault(hexagon) - remaining;
                }
            }
        }

        private void SeeBuildings()
        {
            foreach (DestructionReport destruction in _view.Report.Destructions)
            {
                if (destruction.OwnerId == _opponent && _compounds.TryGetValue(destruction.Hexagon, out Compound standing))
                {
                    // Destroyed, so its price does not come back.
                    _compounds[destruction.Hexagon] = Compound.PerBuilding(x => Math.Max(0, standing[x] - destruction.Buildings[x]));
                }
            }
            foreach ((Hexagon hexagon, HexagonObservation observation) in _view.Observations)
            {
                if (observation.Visibility < FogOfWar.StaticObservationThreshold)
                {
                    continue;
                }
                Compound seen = observation.OpponentCompounds.GetValueOrDefault(_opponent);
                Compound imagined = _compounds.GetValueOrDefault(hexagon);
                if (seen == imagined)
                {
                    continue;
                }
                _compounds[hexagon] = seen;
                // Buildings imagined in construction are the ones that now stand.
                Compound surplus = Compound.PerBuilding(x => Math.Max(0, seen[x] - imagined[x]));
                foreach (TurnHexagon key in _constructions.Keys.Where(x => x.Hexagon == hexagon).OrderBy(x => x.Turn).ToList())
                {
                    Compound pending = _constructions[key];
                    Compound done = Compound.PerBuilding(x => Math.Min(pending[x], surplus[x]));
                    _constructions[key] = pending - done;
                    surplus -= done;
                }
                Compound missing = Compound.PerBuilding(x => Math.Max(0, imagined[x] - seen[x]));
                _matter += Costs.Construction(_settings, missing).Matter - Costs.Construction(_settings, surplus).Matter;
                foreach (TurnHexagon key in _trainings.Keys.Where(x => x.Hexagon == hexagon).ToList())
                {
                    Army slots = Occupancy.TrainingSlots(seen);
                    Army training = _trainings[key];
                    Army kept = Army.Min(training, slots);
                    _matter += Costs.Training(_settings, training - kept).Matter;
                    _trainings[key] = kept;
                }
            }
        }

        /// <summary>
        /// Units of a type the opponent has no known training building for and never showed in a
        /// fight are taken for units of the types it trains. Only once its training buildings are known.
        /// </summary>
        private void Retype()
        {
            Army slots = Army.Empty;
            foreach (Compound compound in _compounds.Values)
            {
                slots += Occupancy.TrainingSlots(compound) with { Dot = 0 };
            }
            if (slots.IsEmpty || !_compounds.Keys.Any(SeesBuildings))
            {
                return;
            }
            Army shown = _knowledge.LastSurvivors.GetValueOrDefault(_opponent);
            foreach (Hexagon hexagon in _armies.Keys.Order().ToList())
            {
                _armies[hexagon] = Retyped(_armies[hexagon]);
            }
            foreach (TurnHexagon key in _trainings.Keys.ToList())
            {
                _trainings[key] = Retyped(_trainings[key]);
            }

            Army Retyped(Army army)
            {
                Army impossible = Army.PerUnit(x => x != Unit.Dot && slots[x] <= 0 && shown[x] <= 0 ? army[x] : 0);
                return impossible.IsEmpty ? army : army - impossible + Produced(impossible.Total);
            }
        }

        /// <summary>
        /// A fight lays the armies open: what fought is taken from what was imagined, what is left stands there.
        /// </summary>
        private void SettleFights()
        {
            foreach ((Hexagon hexagon, FightReport fight) in _view.Report.Fights.OrderBy(x => x.Key))
            {
                if (!fight.Armies.TryGetValue(_opponent, out Army fought))
                {
                    continue;
                }
                Take(hexagon, fought);
                Army left = _armies.GetValueOrDefault(hexagon);
                _armies[hexagon] = fought - fight.Losses.GetValueOrDefault(_opponent);
                _settled.Add(hexagon);
                if (!left.IsEmpty)
                {
                    // Imagined here, but they did not fight, so they are somewhere else.
                    Hide(hexagon, left);
                }
            }
        }

        /// <summary>
        /// A neutral army that is gone without a fight of the player cost the opponent the units
        /// that a clear victory over it costs.
        /// </summary>
        private void SeeGuards()
        {
            foreach ((Hexagon hexagon, Army guard) in _imagined.NeutralArmies.OrderBy(x => x.Key))
            {
                if (!SeesUnits(hexagon) || _view.Report.Fights.ContainsKey(hexagon) ||
                    Seen(hexagon)!.OpponentUnitCounts.GetValueOrDefault(Neutral.Id) > 0)
                {
                    continue;
                }
                Army fighters = Fighters();
                Army attackers = fighters.Total > 2 * guard.Total ? fighters : Produced(2 * guard.Total);
                Army losses = Combat.Duel(_settings, new Combatant() { Army = attackers }, new Combatant() { Army = guard }).First.Losses;
                _anywhere = true;
                TakeFighters(hexagon, losses.Total);
                _anywhere = false;
            }
        }

        private void SeeUnits()
        {
            Army hidden = Army.Empty;
            Hexagon lostAt = default;
            foreach (Hexagon hexagon in _view.Observations.Keys.Order())
            {
                if (!SeesUnits(hexagon) || _settled.Contains(hexagon))
                {
                    continue;
                }
                int seen = Seen(hexagon)!.OpponentUnitCounts.GetValueOrDefault(_opponent);
                Army imagined = _armies.GetValueOrDefault(hexagon);
                if (seen >= imagined.Total)
                {
                    continue;
                }
                bool plane = _compounds.GetValueOrDefault(hexagon).Plane > 0;
                Army kept = plane ? Part(imagined, seen, dotsFirst: true) : Part(imagined, seen, dotsFirst: false);
                _armies[hexagon] = kept;
                hidden += imagined - kept;
                lostAt = hexagon;
            }
            if (!hidden.IsEmpty)
            {
                Hide(lostAt, hidden);
            }
            foreach (Hexagon hexagon in _view.Observations.Keys.Order())
            {
                if (!SeesUnits(hexagon) || _settled.Contains(hexagon))
                {
                    continue;
                }
                int seen = Seen(hexagon)!.OpponentUnitCounts.GetValueOrDefault(_opponent);
                Army imagined = _armies.GetValueOrDefault(hexagon);
                int more = seen - imagined.Total;
                if (more <= 0)
                {
                    continue;
                }
                int dots = 0;
                if (_compounds.GetValueOrDefault(hexagon).Plane > 0)
                {
                    dots = Math.Clamp(Harvest.Capacity(_settings, hexagon).Dot - imagined.Dot, 0, more);
                }
                else if (seen == 1 && Fighters().IsEmpty)
                {
                    dots = 1;
                }
                Army arrived = TakeNearest(hexagon, new Army() { Dot = (short)dots });
                arrived += TakeFighters(hexagon, more - dots);
                int unknown = more - arrived.Total;
                if (unknown > 0)
                {
                    // Dots that came along, then units nobody knew of, as far as they can have been paid.
                    arrived += TakeNearest(hexagon, new Army() { Dot = (short)unknown }, charge: false);
                    unknown = more - arrived.Total;
                    int price = Costs.Training(_settings, Unit.Triangle).Matter;
                    Army bought = Produced(Math.Clamp(_matter / price, 0, unknown));
                    bought += new Army() { Dot = (short)(unknown - bought.Total) };
                    _matter -= Costs.Training(_settings, bought).Matter;
                    arrived += bought;
                }
                _armies[hexagon] = imagined + arrived;
            }
        }

        /// <summary>
        /// Units that are not where they were imagined and not in sight stand on the nearest hexagon out of sight.
        /// </summary>
        private void Hide(Hexagon from, Army army)
        {
            Hexagon? best = null;
            int bestDistance = int.MaxValue;
            foreach (Hexagon hexagon in _settings.Hexagons)
            {
                if (SeesUnits(hexagon))
                {
                    continue;
                }
                int home = _compounds.Count == 0 ? 0 : _compounds.Keys.Min(hexagon.DistanceTo);
                int distance = (from.DistanceTo(hexagon) * 2) + home;
                if (distance < bestDistance)
                {
                    best = hexagon;
                    bestDistance = distance;
                }
            }
            if (best is Hexagon place)
            {
                _armies[place] = _armies.GetValueOrDefault(place) + army;
            }
            else
            {
                // Everything is in sight, so the units do not exist.
                _matter += Costs.Training(_settings, army).Matter;
            }
        }

        private Army Fighters()
        {
            Army sum = Army.Empty;
            foreach (Army army in _armies.Values)
            {
                sum += army with { Dot = 0 };
            }
            return sum;
        }

        /// <summary>
        /// Takes exactly this army from the imagined units, the nearest first; what is missing was paid with matter.
        /// </summary>
        private void Take(Hexagon hexagon, Army army)
        {
            // Whoever fought may have been imagined anywhere, in sight too: what is in sight is set right after.
            _anywhere = true;
            Army taken = TakeNearest(hexagon, army, charge: false);
            Army missing = army - taken;
            if (missing.IsEmpty)
            {
                _anywhere = false;
                return;
            }
            // Other types than imagined: the units are the same ones, only of another type.
            Army others = TakeFighters(hexagon, missing.Total - missing.Dot);
            _matter -= Costs.Training(_settings, missing).Matter - Costs.Training(_settings, others).Matter;
            _anywhere = false;
        }

        private bool _anywhere;

        private Army TakeNearest(Hexagon hexagon, Army army, bool charge = true)
        {
            Army taken = Army.Empty;
            foreach (Hexagon source in Sources(hexagon))
            {
                Army part = Army.Min(_armies[source], army - taken);
                _armies[source] -= part;
                taken += part;
            }
            if (charge && taken != army)
            {
                _matter -= Costs.Training(_settings, army - taken).Matter;
                return army;
            }
            return taken;
        }

        private Army TakeFighters(Hexagon hexagon, int count)
        {
            Army taken = Army.Empty;
            foreach (Hexagon source in Sources(hexagon))
            {
                int left = count - taken.Total;
                if (left <= 0)
                {
                    break;
                }
                Army part = Part(_armies[source] with { Dot = 0 }, left, dotsFirst: false);
                _armies[source] -= part;
                taken += part;
            }
            foreach (TurnHexagon key in _trainings.Keys.OrderBy(x => x.Turn).ThenBy(x => x.Hexagon).ToList())
            {
                int left = count - taken.Total;
                if (left <= 0)
                {
                    break;
                }
                Army part = Part(_trainings[key] with { Dot = 0 }, left, dotsFirst: false);
                _trainings[key] -= part;
                taken += part;
            }
            return taken;
        }

        /// <summary>
        /// Hexagons with imagined units out of sight, nearest first. What stands in sight is counted already.
        /// </summary>
        private List<Hexagon> Sources(Hexagon hexagon)
        {
            return [.. _armies.Keys
                .Where(x => !_settled.Contains(x) && (_anywhere || !SeesUnits(x)))
                .OrderBy(hexagon.DistanceTo)
                .ThenBy(x => x)];
        }

        /// <summary>
        /// Fighting units of the types the known training buildings of the opponent train.
        /// </summary>
        private Army Produced(int count)
        {
            Army slots = Army.Empty;
            foreach (Compound compound in _compounds.Values)
            {
                slots += Occupancy.TrainingSlots(compound) with { Dot = 0 };
            }
            if (slots.IsEmpty)
            {
                slots = FightingUnits.OneOfEach;
            }
            return Part(count * slots, count, dotsFirst: false);
        }

        /// <summary>
        /// An opponent that cannot have paid its units has fewer of them; one that would hoard has more.
        /// </summary>
        private void BalanceBooks()
        {
            int price = Costs.Training(_settings, Unit.Triangle).Matter;
            int certain = _trustsFights ? _knowledge.LastSurvivors.GetValueOrDefault(_opponent).Total : 0;
            while (_matter < 0 && (certain == 0 || Fighters().Total > certain))
            {
                Army hidden = Army.Empty;
                Hexagon at = default;
                foreach ((Hexagon hexagon, Army army) in _armies.OrderBy(x => x.Key))
                {
                    Army fighters = army with { Dot = 0 };
                    if (!SeesUnits(hexagon) && fighters.Total > hidden.Total)
                    {
                        hidden = fighters;
                        at = hexagon;
                    }
                }
                if (hidden.IsEmpty)
                {
                    break;
                }
                _armies[at] -= Part(hidden, 1, dotsFirst: false);
                _matter += price;
            }
            if (_trustsFights)
            {
                StrikeDots();
            }
            int slots = 0;
            Hexagon home = default;
            foreach ((Hexagon hexagon, Compound compound) in _compounds.OrderBy(x => x.Key))
            {
                int here = Occupancy.TrainingSlots(compound).Total - compound.Plane;
                if (here > slots)
                {
                    slots = here;
                    home = hexagon;
                }
            }
            int hoard = 300 + (slots * price);
            if (slots > 0 && _matter > hoard)
            {
                int bought = (_matter - hoard) / price;
                if (bought > 0)
                {
                    _matter -= bought * price;
                    Army army = Produced(bought);
                    if (SeesUnits(home))
                    {
                        Hide(home, army);
                    }
                    else
                    {
                        _armies[home] = _armies.GetValueOrDefault(home) + army;
                    }
                }
            }
        }

        /// <summary>
        /// Takes dots off the books that are out of sight and on no field.
        /// </summary>
        private void StrikeDots()
        {
            int price = Costs.Training(_settings, Unit.Dot).Matter;
            foreach (Hexagon hexagon in _armies.Keys.Order().ToList())
            {
                if (SeesUnits(hexagon) || _compounds.GetValueOrDefault(hexagon).Plane > 0)
                {
                    continue;
                }
                while (_matter < 0 && _armies[hexagon].Dot > 0)
                {
                    _armies[hexagon] -= Army.FromUnit(Unit.Dot, 1);
                    _matter += price;
                }
            }
        }

        /// <summary>
        /// A part of the army with the number of units, the fighting types in their proportions.
        /// </summary>
        private static Army Part(Army army, int units, bool dotsFirst)
        {
            if (units >= army.Total)
            {
                return army;
            }
            if (units <= 0)
            {
                return Army.Empty;
            }
            int fighters = army.Total - army.Dot;
            int dots = dotsFirst ? Math.Min(units, army.Dot) : Math.Max(0, units - fighters);
            int left = units - dots;
            Army part = left == 0 ? Army.Empty : (army with { Dot = 0 }).ScaleToTotal((double)left / fighters, left);
            return part with { Dot = (short)dots };
        }
    }
}
