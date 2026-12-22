using Simulturn.Core.Assessment;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Bots.Catalog.Search;

/// <summary>
/// The game state as the <see cref="SearchBot"/> believes it to be: its own part is what its view
/// shows, the part of every opponent is a guess. Every turn the bot plays the last state on, the
/// opponents by a <see cref="Script"/>, and then puts right whatever the new view shows: the
/// matter and the buildings on the hexagons in sight, the number of units where units are seen,
/// the armies of a fight, the upgrades a fight laid open, who is defeated. A correction moves
/// matter between what an opponent owns and its store, so that what it is believed to own keeps
/// to what it is believed to have harvested. All of this is a guess of the bot, not a rule.
/// </summary>
internal sealed class Belief
{
    private readonly Terrain _terrain;
    private readonly GameSettings _settings;
    private readonly string _playerId;
    private readonly Dictionary<string, Plan> _plans = [];

    /// <param name="view">The first view of the bot.</param>
    public Belief(Terrain terrain, PlayerGameState view, Knowledge knowledge, Plan opponentPlan)
    {
        _terrain = terrain;
        _settings = terrain.Settings;
        _playerId = view.PlayerId;
        foreach (string opponent in terrain.Players.Where(x => x != view.PlayerId))
        {
            _plans.Add(opponent, opponentPlan);
        }
        GameState start = new(_settings);
        State = Correct(GameState.FromParts(_settings, view.Turn, start.PlayerStates, start.RemainingMatter, start.NeutralArmies), null, view, knowledge);
    }

    /// <summary>
    /// The believed state of the turn of the last view.
    /// </summary>
    public GameState State { get; private set; }

    /// <summary>
    /// The plan the opponent is believed to follow where nothing is seen of it, with its
    /// pioneers where they are believed to be.
    /// </summary>
    public Plan PlanOf(string playerId)
    {
        return _plans[playerId];
    }

    /// <summary>
    /// From now on the opponents are believed to train this mix where the bot sees no buildings of theirs.
    /// </summary>
    public void Expect(Army mix)
    {
        foreach (string playerId in _plans.Keys.ToList())
        {
            _plans[playerId] = _plans[playerId] with { Mix = mix };
        }
    }

    /// <summary>
    /// Carries the belief into the turn of the view.
    /// </summary>
    /// <param name="ownCommands">The commands the bot gave in the turn before the view.</param>
    public void Advance(PlayerGameState view, Knowledge knowledge, IReadOnlyDictionary<Hexagon, Command> ownCommands)
    {
        GameState state = State;
        TurnReport? report = null;
        while (state.Turn < view.Turn)
        {
            Dictionary<string, IReadOnlyDictionary<Hexagon, Command>> commands = [];
            foreach (string playerId in _terrain.Players)
            {
                if (Standing.IsDefeated(state.PlayerStates[playerId]))
                {
                    continue;
                }
                if (playerId == _playerId)
                {
                    if (state.Turn == view.Turn - 1)
                    {
                        commands.Add(playerId, ownCommands);
                    }
                    continue;
                }
                Script script = new(_terrain, playerId, _plans[playerId]);
                commands.Add(playerId, script.Commands(state));
                _plans[playerId] = script.Continued();
            }
            TurnResult result = TurnResolution.Resolve(state, commands);
            state = result.State;
            report = result.Report;
        }
        State = Correct(state, report, view, knowledge);
    }

    private GameState Correct(GameState predicted, TurnReport? report, PlayerGameState view, Knowledge knowledge)
    {
        var remaining = predicted.RemainingMatter.ToBuilder();
        var neutral = predicted.NeutralArmies.ToBuilder();
        HashSet<Hexagon> inSight = [];
        foreach (Hexagon hexagon in _terrain.Hexagons)
        {
            if (view.Observations.TryGetValue(hexagon, out HexagonObservation? observation) && observation.Visibility >= FogOfWar.UnitObservationThreshold)
            {
                inSight.Add(hexagon);
            }
        }
        List<Opponent> opponents = [];
        foreach (string playerId in _terrain.Players)
        {
            if (playerId != _playerId)
            {
                opponents.Add(new Opponent(playerId, predicted.PlayerStates[playerId], _terrain.Homes[playerId]));
            }
        }

        foreach (Hexagon hexagon in _terrain.Hexagons)
        {
            if (!view.Observations.TryGetValue(hexagon, out HexagonObservation? observation) || observation.Visibility < FogOfWar.StaticObservationThreshold)
            {
                continue;
            }
            CorrectMatter(hexagon, observation, opponents, remaining);
            CorrectBuildings(hexagon, observation, opponents);
        }
        foreach (Opponent opponent in opponents)
        {
            CorrectFights(report, view, opponent, inSight);
            CorrectUnits(view, opponent, inSight, remaining);
        }
        CorrectGuards(view, inSight, neutral);

        var players = ImmutableDictionary.CreateBuilder<string, PlayerState>();
        players.Add(_playerId, view.PlayerState);
        foreach (Opponent opponent in opponents)
        {
            foreach ((Upgrade upgrade, byte level) in knowledge.UpgradesOf(opponent.Id))
            {
                if (level > opponent.UpgradeLevels.GetValueOrDefault(upgrade))
                {
                    opponent.UpgradeLevels[upgrade] = level;
                }
            }
            CorrectStanding(opponent, view);
            players.Add(opponent.Id, opponent.ToPlayerState(_settings));
        }
        return GameState.FromParts(_settings, view.Turn, players.ToImmutable(), remaining.ToImmutable(), neutral.ToImmutable());
    }

    /// <summary>
    /// A fight shows the army of an opponent as it was and what is left of it. Units the belief
    /// did not have there came from where the bot does not see; units it had there but that did
    /// not fight are somewhere else.
    /// </summary>
    private void CorrectFights(TurnReport? report, PlayerGameState view, Opponent opponent, HashSet<Hexagon> inSight)
    {
        foreach (Hexagon hexagon in view.Report.Fights.Keys.Order())
        {
            FightReport fight = view.Report.Fights[hexagon];
            if (!fight.Armies.TryGetValue(opponent.Id, out Army army))
            {
                continue;
            }
            Army believed = report is not null && report.Fights.TryGetValue(hexagon, out FightReport? fought) && fought.Armies.TryGetValue(opponent.Id, out Army before)
                ? before
                : opponent.Armies.GetValueOrDefault(hexagon);
            int more = army.Total - believed.Total;
            if (more > 0)
            {
                Army found = opponent.TakeUnseen(hexagon, more, inSight);
                opponent.Matter -= (more - found.Total) * Price(army) / Math.Max(1, army.Total);
            }
            else if (more < 0)
            {
                opponent.Armies.Remove(hexagon);
                Release(opponent, hexagon, Apportion(believed, -more), inSight);
            }
            Set(opponent.Armies, hexagon, army - fight.Losses.GetValueOrDefault(opponent.Id));
        }
    }

    /// <summary>
    /// Matter that is gone without the bot having taken it was harvested by the opponent with a plane there.
    /// </summary>
    private static void CorrectMatter(Hexagon hexagon, HexagonObservation observation, List<Opponent> opponents, ImmutableDictionary<Hexagon, int>.Builder remaining)
    {
        int believed = remaining.GetValueOrDefault(hexagon);
        if (observation.RemainingMatter is not int seen || seen == believed)
        {
            return;
        }
        remaining[hexagon] = seen;
        foreach (Opponent opponent in opponents)
        {
            if (observation.OpponentCompounds.GetValueOrDefault(opponent.Id).Plane > 0)
            {
                opponent.Matter += believed - seen;
                return;
            }
        }
    }

    /// <summary>
    /// A building the belief had pending is done; one it did not have was paid, one that is not
    /// there was not.
    /// </summary>
    private void CorrectBuildings(Hexagon hexagon, HexagonObservation observation, List<Opponent> opponents)
    {
        foreach (Opponent opponent in opponents)
        {
            Compound seen = observation.OpponentCompounds.GetValueOrDefault(opponent.Id);
            Compound had = opponent.Compounds.GetValueOrDefault(hexagon);
            if (seen == had)
            {
                continue;
            }
            foreach (Building building in Enum.GetValues<Building>())
            {
                int more = seen[building] - had[building];
                if (more > 0)
                {
                    more -= opponent.TakePending(hexagon, building, more);
                }
                opponent.Matter -= more * Costs.Construction(_settings, building).Matter;
            }
            Set(opponent.Compounds, hexagon, seen);
        }
    }

    /// <summary>
    /// The number of units seen on every hexagon in sight. Units do not vanish and do not appear:
    /// units that are not where the belief had them went to where the bot does not see, and units
    /// the belief did not have came from there. Only what is left over then is new, or was never there.
    /// </summary>
    private void CorrectUnits(PlayerGameState view, Opponent opponent, HashSet<Hexagon> inSight, ImmutableDictionary<Hexagon, int>.Builder remaining)
    {
        List<(Hexagon Hexagon, Army Army)> gone = [];
        List<(Hexagon Hexagon, int Units)> missing = [];
        foreach (Hexagon hexagon in _terrain.Hexagons)
        {
            if (!inSight.Contains(hexagon))
            {
                continue;
            }
            int seen = view.Observations[hexagon].OpponentUnitCounts.GetValueOrDefault(opponent.Id);
            Army had = opponent.Armies.GetValueOrDefault(hexagon);
            if (had.Total > seen)
            {
                Army stays = Shrink(had, seen);
                Set(opponent.Armies, hexagon, stays);
                gone.Add((hexagon, had - stays));
            }
            else if (had.Total < seen)
            {
                missing.Add((hexagon, seen - had.Total));
            }
        }
        foreach ((Hexagon hexagon, int units) in missing)
        {
            int left = units;
            Army arrived = Army.Empty;
            // Units that left a hexagon in sight for another one in sight.
            for (int index = 0; index < gone.Count && left > 0; index++)
            {
                Army part = Shrink(gone[index].Army, Math.Min(left, gone[index].Army.Total), dotsFirst: false);
                gone[index] = (gone[index].Hexagon, gone[index].Army - part);
                arrived += part;
                left -= part.Total;
            }
            if (left > 0)
            {
                Army found = opponent.TakeUnseen(hexagon, left, inSight);
                arrived += found;
                left -= found.Total;
            }
            if (left > 0)
            {
                Army had = opponent.Armies.GetValueOrDefault(hexagon) + arrived;
                bool harvests = opponent.Compounds.GetValueOrDefault(hexagon).Plane > 0 && remaining.GetValueOrDefault(hexagon) > 0;
                int dots = harvests ? Math.Clamp(Harvest.Capacity(_settings, hexagon).Dot - had.Dot, 0, left) : 0;
                Army fighters = had with { Dot = 0 };
                Army created = Apportion(fighters.IsEmpty ? opponent.Mix() : fighters, left - dots) with { Dot = (short)dots };
                opponent.Matter -= Price(created);
                arrived += created;
            }
            Set(opponent.Armies, hexagon, opponent.Armies.GetValueOrDefault(hexagon) + arrived);
        }
        foreach ((Hexagon hexagon, Army army) in gone)
        {
            if (!army.IsEmpty)
            {
                Release(opponent, hexagon, army, inSight);
            }
        }
        Retype(view, opponent, inSight, remaining);
    }

    /// <summary>
    /// What the units in sight are, as far as their number tells: where the opponent harvests,
    /// as many of them as harvest there are dots and the rest fighting units. Anywhere else two
    /// units or more are fighting units: dots do not walk in groups, and taking an army for
    /// dots costs more than the other way round. A fight of this turn showed what they are.
    /// </summary>
    private void Retype(PlayerGameState view, Opponent opponent, HashSet<Hexagon> inSight, ImmutableDictionary<Hexagon, int>.Builder remaining)
    {
        foreach (Hexagon hexagon in _terrain.Hexagons)
        {
            Army army = opponent.Armies.GetValueOrDefault(hexagon);
            if (army.IsEmpty || !inSight.Contains(hexagon) || (view.Report.Fights.TryGetValue(hexagon, out FightReport? fight) && fight.Armies.ContainsKey(opponent.Id)))
            {
                continue;
            }
            bool harvests = opponent.Compounds.GetValueOrDefault(hexagon).Plane > 0 && remaining.GetValueOrDefault(hexagon) > 0;
            int dots = harvests ? Math.Min(army.Total, Harvest.Capacity(_settings, hexagon).Dot) : army.Total == 1 ? army.Dot : 0;
            if (dots == army.Dot)
            {
                continue;
            }
            Army fighters = army with { Dot = 0 };
            Army retyped = Apportion(fighters.IsEmpty ? opponent.Mix() : fighters, army.Total - dots) with { Dot = (short)dots };
            opponent.Matter -= Price(retyped) - Price(army);
            Set(opponent.Armies, hexagon, retyped);
        }
    }

    /// <summary>
    /// Units that are not where the belief had them: they went to a hexagon out of sight they
    /// reach from there, the one nearest to their home. Where every such hexagon is in sight,
    /// they are at home, and when the bot sees that too, they never were.
    /// </summary>
    private void Release(Opponent opponent, Hexagon origin, Army army, HashSet<Hexagon> inSight)
    {
        Hexagon? refuge = null;
        foreach (Hexagon hexagon in _terrain.Reachable(origin, army))
        {
            if (!inSight.Contains(hexagon) && (refuge is not Hexagon known || opponent.Home.DistanceTo(hexagon) < opponent.Home.DistanceTo(known)))
            {
                refuge = hexagon;
            }
        }
        refuge ??= inSight.Contains(opponent.Home) ? null : opponent.Home;
        if (refuge is Hexagon place)
        {
            Set(opponent.Armies, place, opponent.Armies.GetValueOrDefault(place) + army);
        }
        else
        {
            opponent.Matter += Price(army);
        }
    }

    private void CorrectGuards(PlayerGameState view, HashSet<Hexagon> inSight, ImmutableDictionary<Hexagon, Army>.Builder neutral)
    {
        foreach ((Hexagon hexagon, FightReport fight) in view.Report.Fights)
        {
            if (fight.Armies.TryGetValue(Neutral.Id, out Army army))
            {
                Set(neutral, hexagon, army - fight.Losses.GetValueOrDefault(Neutral.Id));
            }
        }
        foreach (Hexagon hexagon in inSight)
        {
            int guards = view.Observations[hexagon].OpponentUnitCounts.GetValueOrDefault(Neutral.Id);
            Army believed = neutral.GetValueOrDefault(hexagon);
            if (believed.Total != guards)
            {
                Set(neutral, hexagon, Apportion(guards <= believed.Total ? believed : _settings.HexagonSettings[hexagon].NeutralArmy, guards));
            }
        }
    }

    /// <summary>
    /// The part of the army with the number of units: its dots first, or its fighting units first.
    /// </summary>
    private static Army Shrink(Army army, int units, bool dotsFirst = true)
    {
        if (units >= army.Total)
        {
            return army;
        }
        Army fighters = army with { Dot = 0 };
        if (dotsFirst)
        {
            int dots = Math.Min(army.Dot, units);
            return Apportion(fighters, units - dots) with { Dot = (short)dots };
        }
        int fighting = Math.Min(fighters.Total, units);
        return Apportion(fighters, fighting) with { Dot = (short)(units - fighting) };
    }

    /// <summary>
    /// The number of fighting units in the proportions of the weights, as far as whole units allow.
    /// </summary>
    private static Army Apportion(Army weights, int units)
    {
        int total = weights.Total;
        if (units <= 0 || total <= 0)
        {
            return Army.Empty;
        }
        Unit[] types = Enum.GetValues<Unit>();
        Army army = Army.PerUnit(unit => weights[unit] * units / total);
        int left = units - army.Total;
        foreach (Unit unit in types.OrderByDescending(x => (double)weights[x] * units / total - weights[x] * units / total).ThenBy(x => x).Take(left))
        {
            army = army.AddUnit(unit, 1);
        }
        return army;
    }

    /// <summary>
    /// A defeated opponent owns nothing. One that is not defeated has a building somewhere: when
    /// the belief has none left, it stands where the bot does not see, nearest to where the
    /// opponent started.
    /// </summary>
    private void CorrectStanding(Opponent opponent, PlayerGameState view)
    {
        if (view.Standing.DefeatedPlayerIds.Contains(opponent.Id))
        {
            opponent.Compounds.Clear();
            opponent.Constructions.Clear();
            opponent.Trainings.Clear();
            opponent.Researches.Clear();
            return;
        }
        if (!Standing.IsDefeated(opponent.Compounds, opponent.Constructions))
        {
            return;
        }
        Hexagon home = _terrain.Homes[opponent.Id];
        Hexagon? hidden = null;
        foreach (Hexagon hexagon in _terrain.Hexagons)
        {
            if (view.Observations.TryGetValue(hexagon, out HexagonObservation? observation) && observation.Visibility >= FogOfWar.StaticObservationThreshold)
            {
                continue;
            }
            if (hidden is not Hexagon known || home.DistanceTo(hexagon) < home.DistanceTo(known))
            {
                hidden = hexagon;
            }
        }
        if (hidden is Hexagon place)
        {
            opponent.Compounds[place] = Compound.FromBuilding(Building.Plane, 1);
        }
    }

    private int Price(Army army)
    {
        return Costs.Training(_settings, army).Matter;
    }

    private static void Set(ImmutableDictionary<Hexagon, Army>.Builder armies, Hexagon hexagon, Army army)
    {
        if (army.IsEmpty)
        {
            armies.Remove(hexagon);
        }
        else
        {
            armies[hexagon] = army;
        }
    }

    private static void Set(ImmutableDictionary<Hexagon, Compound>.Builder compounds, Hexagon hexagon, Compound compound)
    {
        if (compound.IsEmpty)
        {
            compounds.Remove(hexagon);
        }
        else
        {
            compounds[hexagon] = compound;
        }
    }

    /// <summary>
    /// The believed state of one opponent while it is put right.
    /// </summary>
    private sealed class Opponent(string id, PlayerState state, Hexagon home)
    {
        public string Id { get; } = id;
        public Hexagon Home { get; } = home;
        public int Matter { get; set; } = state.Matter;
        public ImmutableDictionary<Hexagon, Army>.Builder Armies { get; } = state.Armies.ToBuilder();
        public ImmutableDictionary<Hexagon, Compound>.Builder Compounds { get; } = state.Compounds.ToBuilder();
        public ImmutableDictionary<TurnHexagon, Army>.Builder Trainings { get; } = state.Trainings.ToBuilder();
        public ImmutableDictionary<TurnHexagon, Compound>.Builder Constructions { get; } = state.Constructions.ToBuilder();
        public ImmutableDictionary<Hexagon, Research>.Builder Researches { get; } = state.Researches.ToBuilder();
        public ImmutableDictionary<Upgrade, byte>.Builder UpgradeLevels { get; } = state.UpgradeLevels.ToBuilder();

        /// <summary>
        /// Takes up to the number of buildings of the type out of the pending constructions on
        /// the hexagon, the earliest first. Gives the number taken.
        /// </summary>
        public int TakePending(Hexagon hexagon, Building building, int count)
        {
            int taken = 0;
            foreach (TurnHexagon key in Constructions.Keys.Where(x => x.Hexagon == hexagon).OrderBy(x => x.Turn).ToList())
            {
                Compound pending = Constructions[key];
                int take = Math.Min(count - taken, pending[building]);
                if (take <= 0)
                {
                    continue;
                }
                Compound left = pending + Compound.FromBuilding(building, (short)-take);
                if (left.IsEmpty)
                {
                    Constructions.Remove(key);
                }
                else
                {
                    Constructions[key] = left;
                }
                taken += take;
            }
            return taken;
        }

        /// <summary>
        /// Takes up to the number of units from the armies out of sight, the nearest to the
        /// hexagon first and fighting units before dots. Gives what it took.
        /// </summary>
        public Army TakeUnseen(Hexagon hexagon, int units, HashSet<Hexagon> inSight)
        {
            Army taken = Army.Empty;
            foreach (Hexagon source in Armies.Keys.Where(x => !inSight.Contains(x) && x != hexagon).OrderBy(hexagon.DistanceTo).ThenBy(x => x).ToList())
            {
                if (taken.Total >= units)
                {
                    break;
                }
                Army army = Armies[source];
                Army part = Shrink(army, Math.Min(units - taken.Total, army.Total), dotsFirst: false);
                taken += part;
                Set(Armies, source, army - part);
            }
            return taken;
        }

        /// <summary>
        /// The fighting units the opponent is believed to have and to train, as weights; without
        /// any, what its training buildings train, and without those every type the same.
        /// </summary>
        public Army Mix()
        {
            Army units = Army.Empty;
            foreach (Army army in Armies.Values)
            {
                units += army;
            }
            foreach (Army training in Trainings.Values)
            {
                units += training;
            }
            units = units with { Dot = 0 };
            if (!units.IsEmpty)
            {
                return units;
            }
            Compound buildings = Compound.Empty;
            foreach (Compound compound in Compounds.Values)
            {
                buildings += compound;
            }
            Army slots = Occupancy.TrainingSlots(buildings) with { Dot = 0 };
            return slots.IsEmpty ? new Army() { Triangle = 1, Circle = 1, Square = 1 } : slots;
        }

        public PlayerState ToPlayerState(GameSettings settings)
        {
            // A training needs its building: what the corrected buildings cannot train is dropped.
            foreach (Hexagon hexagon in Trainings.Keys.Select(x => x.Hexagon).Distinct().ToList())
            {
                Army slots = Occupancy.TrainingSlots(Compounds.GetValueOrDefault(hexagon));
                foreach (TurnHexagon key in Trainings.Keys.Where(x => x.Hexagon == hexagon).OrderByDescending(x => x.Turn).ToList())
                {
                    Army training = Trainings[key];
                    Army kept = Army.Min(training, Army.PerUnit(unit => Math.Max(0, (int)slots[unit])));
                    slots -= kept;
                    Matter += Costs.Training(settings, training - kept).Matter;
                    if (kept.IsEmpty)
                    {
                        Trainings.Remove(key);
                    }
                    else
                    {
                        Trainings[key] = kept;
                    }
                }
            }
            ImmutableDictionary<Upgrade, byte> upgradeLevels = UpgradeLevels.ToImmutable();
            return new PlayerState()
            {
                Matter = Math.Max(0, Matter),
                Armies = Armies.ToImmutable(),
                Compounds = Compounds.ToImmutable(),
                Trainings = Trainings.ToImmutable(),
                Constructions = Constructions.ToImmutable(),
                Researches = Researches.ToImmutable(),
                UpgradeLevels = upgradeLevels,
                UsedSpace = Occupancy.UsedSpace(settings, Armies.Values, Trainings.Values),
                AvailableSpace = Occupancy.AvailableSpace(settings, upgradeLevels, Compounds.Values)
            };
        }
    }
}
