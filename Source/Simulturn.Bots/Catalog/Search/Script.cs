using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Bots.Catalog.Search;

/// <summary>
/// Plays a <see cref="Plan"/>: turn by turn it gives the commands of one player in a game state.
/// The <see cref="SearchBot"/> plays every plan it compares with it, for itself and for the
/// opponents, and hands in the commands of the first turn of the plan it chose. So a script is
/// fast and plain: it reads the full state, and where it reacts to an opponent it only reacts to
/// units its player would see. It keeps the marches and the pioneers of its plan as they go on.
/// Every limit and price comes from the engine, the commands it gives are valid.
/// <para>
/// A turn: the marches go on, the units that are on none protect what an army in sight
/// threatens or give way where they cannot, the rest gathers; the dots harvest, fill up the
/// hexagons that lack harvesters and claim new ones; then the matter is spent in the order of
/// the <see cref="Effort"/> of the plan.
/// </para>
/// </summary>
internal sealed class Script
{
    private static readonly Army _oneDot = Army.FromUnit(Unit.Dot, 1);

    /// <summary>
    /// The units lost to a neutral army may cost at most the matter on its hexagon divided by this.
    /// </summary>
    private const int GuardLossShare = 10;

    /// <summary>
    /// Fighting units of an opponent within this distance keep the units of a hexagon from
    /// leaving for a neutral army.
    /// </summary>
    private const int GuardCalm = 2;

    private readonly Terrain _terrain;
    private readonly GameSettings _settings;
    private readonly string _playerId;
    private readonly Plan _plan;
    private readonly List<March> _marches;
    private readonly List<Trek> _treks;
    private readonly Hexagon _home;
    private readonly Dictionary<Hexagon, Site> _sites = [];
    private readonly List<Site> _ordered = [];
    private readonly List<GameState> _states = [];
    private readonly List<Threat> _threats = [];
    private readonly HashSet<Hexagon> _busy = [];
    private readonly HashSet<Hexagon> _waiting = [];
    private readonly HashSet<Hexagon> _unsafe = [];
    private readonly HashSet<Hexagon> _claimed = [];
    private readonly Army _trainingPrices;
    private readonly Compound _constructionPrices;
    private GameState _state = null!;
    private PlayerState _player = null!;
    private Hexagon? _scout;
    private int _matter;
    private int _space;
    private int _pioneers;

    public Script(Terrain terrain, string playerId, Plan plan)
    {
        _terrain = terrain;
        _settings = terrain.Settings;
        _playerId = playerId;
        _plan = plan;
        _marches = [.. plan.Marches];
        _treks = [.. plan.Treks];
        _scout = plan.Scout;
        _home = terrain.Homes[playerId];
        _trainingPrices = Costs.TrainingPrices(_settings);
        _constructionPrices = Costs.ConstructionPrices(_settings);
    }

    /// <summary>
    /// The plan as it stands after the turns played: the marches, the pioneers and the scout
    /// where they got to.
    /// </summary>
    public Plan Continued()
    {
        return _plan with { Marches = [.. _marches], Treks = [.. _treks], Scout = _scout };
    }

    /// <summary>
    /// The commands of the player for the turn of the state. The player must not be defeated.
    /// </summary>
    /// <param name="doubts">
    /// Other states the player takes for possible. Its own part is the same in them. It enters
    /// a fight only if it wins it in every one of them.
    /// </param>
    public Dictionary<Hexagon, Command> Commands(GameState state, IReadOnlyList<GameState>? doubts = null)
    {
        _state = state;
        _states.Clear();
        _states.Add(state);
        if (doubts is not null)
        {
            _states.AddRange(doubts);
        }
        _player = state.PlayerStates[_playerId];
        _matter = _player.Matter;
        _space = _player.AvailableSpace - _player.UsedSpace;
        ReadSites();
        ReadThreats();
        ClearGuards();
        March();
        MoveScout();
        Defend();
        Rally();
        MoveDots();
        Purchase();
        return Build();
    }

    private void ReadSites()
    {
        _sites.Clear();
        _busy.Clear();
        _waiting.Clear();
        _unsafe.Clear();
        _claimed.Clear();
        _pioneers = 0;
        foreach ((Hexagon hexagon, Army army) in _player.Armies)
        {
            At(hexagon).Army = army;
        }
        foreach ((Hexagon hexagon, Compound compound) in _player.Compounds)
        {
            At(hexagon).Compound = compound;
        }
        foreach ((TurnHexagon key, Army training) in _player.Trainings)
        {
            At(key.Hexagon).Trainings += training;
        }
        foreach ((TurnHexagon key, Compound construction) in _player.Constructions)
        {
            At(key.Hexagon).Constructions += construction;
        }
        foreach (Hexagon hexagon in _player.Researches.Keys)
        {
            At(hexagon).Research = true;
        }
        Sort();
    }

    private Site At(Hexagon hexagon)
    {
        if (!_sites.TryGetValue(hexagon, out Site? site))
        {
            site = new Site(hexagon);
            _sites.Add(hexagon, site);
        }
        return site;
    }

    /// <summary>
    /// A dictionary has no order, so everything that picks among the sites walks them sorted.
    /// </summary>
    private void Sort()
    {
        _ordered.Clear();
        _ordered.AddRange(_sites.Values);
        _ordered.Sort(static (x, y) => x.Hexagon.CompareTo(y.Hexagon));
    }

    // ---------------------------------------------------------------- fighting units

    /// <summary>
    /// The fighting units of the opponents the player sees.
    /// </summary>
    private void ReadThreats()
    {
        _threats.Clear();
        foreach (string opponent in _terrain.Players)
        {
            if (opponent == _playerId)
            {
                continue;
            }
            PlayerState other = _state.PlayerStates[opponent];
            foreach (Hexagon hexagon in other.Armies.Keys.Order())
            {
                Army fighters = Fighters(other.Armies[hexagon]);
                if (!fighters.IsEmpty && Sees(hexagon))
                {
                    _threats.Add(new Threat(opponent, hexagon, fighters));
                }
            }
        }
    }

    private bool Sees(Hexagon hexagon)
    {
        foreach (Site site in _ordered)
        {
            if (!site.Army.IsEmpty && _terrain.SeesUnits(site.Hexagon.DistanceTo(hexagon)))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// A player that expands and finds no free hexagon to claim clears a guarded one: the
    /// fighting units of a hexagon that are on no march go for the nearest neutral army on a
    /// hexagon worth a plane, if they win and lose little, measured by the matter there. Growing
    /// comes before a march of the plan: a plan that wants the units elsewhere does not expand.
    /// One such march at a time, and none from a hexagon fighting units of an opponent are near.
    /// </summary>
    private void ClearGuards()
    {
        if (!_plan.Expand || _state.NeutralArmies.Count == 0)
        {
            return;
        }
        foreach (March march in _marches)
        {
            if (!march.Raze && _state.NeutralArmies.ContainsKey(march.Target))
            {
                return;
            }
        }
        foreach (Hexagon hexagon in _terrain.Hexagons)
        {
            if (IsToClaim(hexagon) && Foreign(hexagon) == 0 && !_treks.Exists(x => x.Target == hexagon))
            {
                return;
            }
        }
        foreach (Site site in _ordered)
        {
            Army fighters = Fighters(site.Staying);
            if (fighters.IsEmpty || _threats.Exists(x => x.Hexagon.DistanceTo(site.Hexagon) <= GuardCalm))
            {
                continue;
            }
            Hexagon? nearest = null;
            foreach ((Hexagon hexagon, Army guards) in _state.NeutralArmies)
            {
                if (guards.IsEmpty || !IsToClaim(hexagon) || Foreign(hexagon) != guards.Total)
                {
                    continue;
                }
                if (nearest is Hexagon known &&
                    (site.Hexagon.DistanceTo(hexagon) > site.Hexagon.DistanceTo(known) ||
                     (site.Hexagon.DistanceTo(hexagon) == site.Hexagon.DistanceTo(known) && hexagon.CompareTo(known) > 0)))
                {
                    continue;
                }
                Dictionary<string, Combatant> combatants = new()
                {
                    { Neutral.Id, new Combatant() { Army = guards, UpgradeLevels = ImmutableDictionary<Upgrade, byte>.Empty } },
                    { _playerId, new Combatant() { Army = fighters, UpgradeLevels = _player.UpgradeLevels } }
                };
                Army losses = Combat.Fight(_settings, combatants).Losses[_playerId];
                if (losses != fighters && losses * _trainingPrices <= Remaining(hexagon) / GuardLossShare)
                {
                    nearest = hexagon;
                }
            }
            if (nearest is Hexagon target)
            {
                _marches.RemoveAll(x => x.Position == site.Hexagon);
                _marches.Add(new March(site.Hexagon, target, 0, Raze: false));
                return;
            }
        }
    }

    /// <summary>
    /// Every march goes one step on. Units that arrived stay while buildings of an opponent stand
    /// there; a march that razes then goes on to the nearest ones left, another one ends.
    /// </summary>
    private void March()
    {
        for (int index = _marches.Count - 1; index >= 0; index--)
        {
            March march = _marches[index];
            Army fighters = _sites.TryGetValue(march.Position, out Site? site) ? Fighters(site.Staying) : Army.Empty;
            if (fighters.IsEmpty || _busy.Contains(march.Position))
            {
                _marches.RemoveAt(index);
                continue;
            }
            if (march.Delay > 0)
            {
                _marches[index] = march with { Delay = march.Delay - 1 };
                _waiting.Add(march.Position);
                continue;
            }
            Hexagon target = march.Target;
            if (march.Position == target)
            {
                if (HasOpponentBuildings(target))
                {
                    _busy.Add(march.Position);
                    continue;
                }
                if (!march.Raze || NearestOpponentBuildings(target) is not Hexagon next)
                {
                    _marches.RemoveAt(index);
                    continue;
                }
                target = next;
            }
            _busy.Add(march.Position);
            if (Step(march.Position, target, fighters, mustBeClear: false) is not Hexagon step ||
                !WinsAt(step, fighters + (_sites.TryGetValue(step, out Site? there) ? there.Staying : Army.Empty)))
            {
                _marches[index] = march with { Target = target };
                continue;
            }
            Move(site!, step, fighters);
            _busy.Add(step);
            _marches[index] = march with { Position = step, Target = target };
        }
    }

    /// <summary>
    /// Whether the army keeps units when it enters the hexagon, in every state the player takes
    /// for possible, against the units there and every fighting unit of their owners that gets
    /// there in the same turn. On a hexagon with buildings of an opponent its fighting units out
    /// of sight count as well: they may have come home. Without anybody there it does.
    /// </summary>
    private bool WinsAt(Hexagon hexagon, Army army)
    {
        foreach (GameState state in _states)
        {
            Dictionary<string, Combatant>? combatants = null;
            if (state.NeutralArmies.TryGetValue(hexagon, out Army guards) && !guards.IsEmpty)
            {
                combatants = [];
                combatants.Add(Neutral.Id, new Combatant() { Army = guards, UpgradeLevels = ImmutableDictionary<Upgrade, byte>.Empty });
            }
            foreach (string opponent in _terrain.Players)
            {
                if (opponent == _playerId || !state.PlayerStates[opponent].Armies.TryGetValue(hexagon, out Army other) || other.IsEmpty)
                {
                    continue;
                }
                // Where the opponent has buildings, the units the player does not see may stand as well.
                bool built = state.PlayerStates[opponent].Compounds.TryGetValue(hexagon, out Compound compound) && !compound.IsEmpty;
                foreach ((Hexagon near, Army army2) in state.PlayerStates[opponent].Armies)
                {
                    Army fighters = Fighters(army2);
                    if (near != hexagon && !fighters.IsEmpty && (_terrain.Reaches(near, hexagon, fighters) || (built && !Sees(near))))
                    {
                        other += fighters;
                    }
                }
                combatants ??= [];
                combatants.Add(opponent, new Combatant() { Army = other, UpgradeLevels = state.PlayerStates[opponent].UpgradeLevels });
            }
            if (combatants is null)
            {
                continue;
            }
            combatants.Add(_playerId, new Combatant() { Army = army, UpgradeLevels = _player.UpgradeLevels });
            if (Combat.Fight(_settings, combatants).Losses[_playerId] == army)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// The units that are on no march protect what the player has: where fighting units of an
    /// opponent in sight reach a hexagon of the player, it holds if the units there keep some
    /// against all of them. If not, the units nearby that are free come to help when that is
    /// enough. Where nothing is enough, whatever can leave gives way.
    /// </summary>
    private void Defend()
    {
        if (_threats.Count == 0)
        {
            return;
        }
        List<Site> sites = [.. _ordered.Where(x => !x.Staying.IsEmpty)];
        sites.Sort((x, y) =>
        {
            int worth = Worth(y).CompareTo(Worth(x));
            return worth != 0 ? worth : x.Hexagon.CompareTo(y.Hexagon);
        });
        List<Site> lost = [];
        foreach (Site site in sites)
        {
            if (!IsThreatened(site.Hexagon) || (site.Hexagon == _scout && site.Compound.IsEmpty))
            {
                continue;
            }
            Army defense = site.Staying;
            if (Survives(site.Hexagon, defense))
            {
                _busy.Add(site.Hexagon);
                continue;
            }
            List<Site> helpers = [];
            foreach (Site helper in _ordered)
            {
                Army help = Free(helper);
                if (helper == site || help.IsEmpty || !_terrain.Reaches(helper.Hexagon, site.Hexagon, help))
                {
                    continue;
                }
                helpers.Add(helper);
                defense += help;
            }
            if (helpers.Count > 0 && Survives(site.Hexagon, defense))
            {
                foreach (Site helper in helpers)
                {
                    Move(helper, site.Hexagon, Free(helper));
                    _busy.Add(helper.Hexagon);
                }
                _busy.Add(site.Hexagon);
                continue;
            }
            _unsafe.Add(site.Hexagon);
            lost.Add(site);
        }
        foreach (Site site in lost)
        {
            Flee(site);
        }
        Sort();
    }

    private int Worth(Site site)
    {
        return site.Compound * _constructionPrices + site.Staying * _trainingPrices;
    }

    private bool IsThreatened(Hexagon hexagon)
    {
        foreach (Threat threat in _threats)
        {
            if (threat.Hexagon == hexagon || _terrain.Reaches(threat.Hexagon, hexagon, threat.Fighters))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Whether the army keeps units on the hexagon against all fighting units in sight that
    /// reach it, in every state the player takes for possible: what the units seen are differs
    /// between them.
    /// </summary>
    private bool Survives(Hexagon hexagon, Army army)
    {
        foreach (GameState state in _states)
        {
            Dictionary<string, Combatant> combatants = [];
            foreach (Threat threat in _threats)
            {
                if (threat.Hexagon != hexagon && !_terrain.Reaches(threat.Hexagon, hexagon, threat.Fighters))
                {
                    continue;
                }
                PlayerState other = state.PlayerStates[threat.PlayerId];
                Army attackers = Fighters(other.Armies.GetValueOrDefault(threat.Hexagon));
                if (combatants.TryGetValue(threat.PlayerId, out Combatant? known))
                {
                    attackers += known.Army;
                }
                combatants[threat.PlayerId] = new Combatant() { Army = attackers, UpgradeLevels = other.UpgradeLevels };
            }
            combatants.Add(_playerId, new Combatant() { Army = army, UpgradeLevels = _player.UpgradeLevels });
            if (Combat.Fight(_settings, combatants).Losses[_playerId] == army)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// The units that can leave go to a hexagon nearby that no fighting unit in sight reaches:
    /// to one with own buildings if there is one, else to the one nearest to home.
    /// </summary>
    private void Flee(Site site)
    {
        if (!site.Compound.IsEmpty && !_ordered.Exists(x => x != site && !x.Compound.IsEmpty && !_unsafe.Contains(x.Hexagon)))
        {
            // Nowhere to go back to from: the last buildings are fought for.
            return;
        }
        Army army = Fighters(site.Staying) with { Dot = (short)MovableDots(site) };
        if (army.IsEmpty)
        {
            return;
        }
        Hexagon? refuge = null;
        bool refugeBuilt = false;
        foreach (Hexagon hexagon in _terrain.Reachable(site.Hexagon, army))
        {
            if (IsThreatened(hexagon) || Foreign(hexagon) > 0)
            {
                continue;
            }
            bool built = _sites.TryGetValue(hexagon, out Site? there) && !there.Compound.IsEmpty;
            if (refuge is not Hexagon known ||
                (built && !refugeBuilt) ||
                (built == refugeBuilt && _home.DistanceTo(hexagon) < _home.DistanceTo(known)))
            {
                refuge = hexagon;
                refugeBuilt = built;
            }
        }
        if (refuge is Hexagon destination)
        {
            Move(site, destination, army);
            _busy.Add(destination);
        }
    }

    /// <summary>
    /// The fighting units with nothing else to do go to the hexagon of the plan to gather.
    /// </summary>
    private void Rally()
    {
        if (_plan.Rally is not Hexagon rally || _unsafe.Contains(rally) || !_sites.TryGetValue(rally, out Site? place) || place.Compound.IsEmpty)
        {
            return;
        }
        foreach (Site site in _ordered.ToArray())
        {
            Army fighters = Free(site);
            if (site.Hexagon == rally || fighters.IsEmpty || _waiting.Contains(site.Hexagon))
            {
                continue;
            }
            if (Step(site.Hexagon, rally, fighters, mustBeClear: true) is Hexagon step && !_unsafe.Contains(step))
            {
                Move(site, step, fighters);
            }
        }
        Sort();
    }

    /// <summary>
    /// The fighting units on the site no march and no defense needs this turn.
    /// </summary>
    private Army Free(Site site)
    {
        return _busy.Contains(site.Hexagon) ? Army.Empty : Fighters(site.Staying);
    }

    // ---------------------------------------------------------------- dots

    /// <summary>
    /// The scout of the plan goes to its post and stays there.
    /// </summary>
    private void MoveScout()
    {
        if (_scout is not Hexagon position)
        {
            return;
        }
        if (_plan.ScoutPost is not Hexagon post || !_sites.TryGetValue(position, out Site? site) || site.Staying.Dot <= 0)
        {
            _scout = null;
            return;
        }
        if (position != post && MovableDots(site) > 0 && Step(position, post, _oneDot, mustBeClear: true) is Hexagon step)
        {
            Move(site, step, _oneDot);
            _scout = step;
            Sort();
        }
    }

    /// <summary>
    /// Dots harvest where they stand. A pioneer walks to the hexagon it claims and waits there
    /// for its plane. A dot with nothing to do goes to the nearest own hexagon that lacks
    /// harvesters. A new pioneer leaves as soon as the matter pays its plane when it arrives.
    /// </summary>
    private void MoveDots()
    {
        bool harvests = _ordered.Exists(IsHarvestOrWillBe);
        bool expands = _plan.Expand || !harvests;
        MoveTreks();
        bool razing = !harvests && _treks.Count == 0 && NearestToClaim(_home) is null && JoinRazing();
        foreach (Site site in _ordered.ToArray())
        {
            int dots = SpareDots(site);
            if (razing || dots <= 0 || _unsafe.Contains(site.Hexagon))
            {
                continue;
            }
            Hexagon? target = NearestHarvestInNeed(site.Hexagon, out int missing);
            if (target is null && site.Compound.IsEmpty)
            {
                // Nothing to harvest anywhere: back to the own buildings, or claim something.
                target = NearestOwnBuildings(site.Hexagon);
                missing = dots;
                if (target is null && expands)
                {
                    Launch(site, 0);
                    continue;
                }
            }
            Army army = Army.FromUnit(Unit.Dot, (short)Math.Min(dots, missing));
            if (target is Hexagon destination && Step(site.Hexagon, destination, army, mustBeClear: true) is Hexagon step && !_unsafe.Contains(step))
            {
                Move(site, step, army);
            }
        }
        if (expands)
        {
            int income = Income();
            // Dots that harvest nothing leave first.
            foreach (Site site in _ordered.Where(x => !x.Compound.IsEmpty).OrderBy(x => IsHarvest(x) ? 1 : 0).ThenBy(x => x.Hexagon).ToArray())
            {
                if (MovableDots(site) - (IsHarvest(site) || site.Staying.Dot <= 1 ? 0 : 1) > 0 && !_unsafe.Contains(site.Hexagon))
                {
                    Launch(site, income);
                }
            }
        }
        Sort();
    }

    /// <summary>
    /// With nothing left to harvest and nothing to claim, the dots that can leave go to the
    /// nearest buildings of an opponent the own fighting units stand on, and help to destroy them.
    /// Whether there are such buildings.
    /// </summary>
    private bool JoinRazing()
    {
        bool any = false;
        foreach (Site site in _ordered.ToArray())
        {
            int dots = MovableDots(site) - (site.Hexagon == _scout ? 1 : 0);
            if (dots <= 0 || _unsafe.Contains(site.Hexagon) || HasOpponentBuildings(site.Hexagon))
            {
                continue;
            }
            Site? nearest = null;
            foreach (Site other in _ordered)
            {
                if (Fighters(other.Staying).IsEmpty || !HasOpponentBuildings(other.Hexagon) || Foreign(other.Hexagon) > 0)
                {
                    continue;
                }
                if (nearest is null || site.Hexagon.DistanceTo(other.Hexagon) < site.Hexagon.DistanceTo(nearest.Hexagon))
                {
                    nearest = other;
                }
            }
            any |= nearest is not null;
            Army army = Army.FromUnit(Unit.Dot, (short)dots);
            if (nearest is not null && Step(site.Hexagon, nearest.Hexagon, army, mustBeClear: true) is Hexagon step)
            {
                Move(site, step, army);
            }
        }
        return any || _ordered.Exists(x => !Fighters(x.Staying).IsEmpty && HasOpponentBuildings(x.Hexagon));
    }

    /// <summary>
    /// The pioneers on their way go one step on; the ones that arrived wait for their plane.
    /// A pioneer whose hexagon is taken or gone gives up.
    /// </summary>
    private void MoveTreks()
    {
        for (int index = _treks.Count - 1; index >= 0; index--)
        {
            Trek trek = _treks[index];
            if (!_sites.TryGetValue(trek.Position, out Site? site) ||
                MovableDots(site) <= 0 ||
                !IsToClaim(trek.Target) ||
                Foreign(trek.Target) > 0 ||
                _claimed.Contains(trek.Target) ||
                _unsafe.Contains(trek.Position))
            {
                _treks.RemoveAt(index);
                continue;
            }
            _claimed.Add(trek.Target);
            _pioneers++;
            if (trek.Position == trek.Target)
            {
                site.Pioneers++;
                continue;
            }
            if (Step(trek.Position, trek.Target, _oneDot, mustBeClear: true) is Hexagon step)
            {
                Move(site, step, _oneDot);
                At(step).Pioneers++;
                _treks[index] = trek with { Position = step };
            }
            else
            {
                site.Pioneers++;
            }
        }
    }

    /// <summary>
    /// Sends a dot of the site to the nearest hexagon to claim that no pioneer goes to yet, if
    /// the matter of the player and its income until the dot arrives pay the planes of all
    /// pioneers.
    /// </summary>
    private void Launch(Site site, int income)
    {
        if (NearestToClaim(site.Hexagon) is not Hexagon target)
        {
            return;
        }
        int lead = Movement.Turns(_settings, _oneDot, site.Hexagon.DistanceTo(target)) ?? int.MaxValue / 2;
        if (_matter + (long)income * lead < (long)_constructionPrices.Plane * (_pioneers + 1))
        {
            return;
        }
        _claimed.Add(target);
        _pioneers++;
        if (site.Hexagon == target)
        {
            site.Pioneers++;
            _treks.Add(new Trek(target, target));
        }
        else if (Step(site.Hexagon, target, _oneDot, mustBeClear: true) is Hexagon step)
        {
            Move(site, step, _oneDot);
            At(step).Pioneers++;
            _treks.Add(new Trek(step, target));
        }
    }

    /// <summary>
    /// The dots of the site that have nothing to do there: on a hexagon that is harvested the
    /// ones beyond the harvesters worth having, elsewhere all that can leave but pioneers, the
    /// scout and one dot that builds where buildings stand.
    /// </summary>
    private int SpareDots(Site site)
    {
        int movable = MovableDots(site);
        if (movable <= 0)
        {
            return 0;
        }
        if (IsHarvestOrWillBe(site))
        {
            return Math.Min(movable, Math.Max(0, -MissingDots(site)));
        }
        int kept = site.Pioneers + (site.Hexagon == _scout ? 1 : 0) + (site.Compound.IsEmpty ? 0 : 1);
        return Math.Max(0, Math.Min(movable, site.Staying.Dot - kept));
    }

    private int MovableDots(Site site)
    {
        if (site.Staying.Dot <= 0)
        {
            return 0;
        }
        return Occupancy.MovableDots(new HexagonOccupancy(site.Army, site.Leaving, site.ArrivingDots, site.Compound, site.Trainings + site.Train, site.Constructions + site.Construct, site.Research || site.ResearchOrder is not null));
    }

    private bool IsHarvest(Site site)
    {
        return site.Compound.Plane > 0 && Remaining(site.Hexagon) > 0;
    }

    private bool IsHarvestOrWillBe(Site site)
    {
        return (site.Compound.Plane > 0 || site.Constructions.Plane > 0 || site.Construct.Plane > 0) && Remaining(site.Hexagon) > 0;
    }

    private int Remaining(Hexagon hexagon)
    {
        return _state.RemainingMatter.GetValueOrDefault(hexagon);
    }

    /// <summary>
    /// The harvesters worth having on the hexagon: as many as harvest there, while every one of
    /// them harvests at least its price before the hexagon runs out.
    /// </summary>
    private int WorthwhileHarvesters(Hexagon hexagon)
    {
        int capacity = Harvest.Capacity(_settings, hexagon).Dot;
        int price = _trainingPrices.Dot;
        return Math.Min(capacity, price > 0 ? Remaining(hexagon) / price : capacity);
    }

    /// <summary>
    /// The dots a hexagon with a plane lacks: the harvesters worth having and one per
    /// construction, minus the dots it will have. Negative if it has dots to spare.
    /// </summary>
    private int MissingDots(Site site)
    {
        int wanted = WorthwhileHarvesters(site.Hexagon) + site.Constructions.Sum() + site.Construct.Sum() + (site.Hexagon == _scout ? 1 : 0);
        return wanted - (site.Staying.Dot + site.Trainings.Dot + site.Train.Dot + site.ArrivingDots);
    }

    private Hexagon? NearestHarvestInNeed(Hexagon origin, out int missing)
    {
        Site? nearest = null;
        missing = 0;
        foreach (Site site in _ordered)
        {
            if (site.Hexagon == origin || !IsHarvestOrWillBe(site) || _unsafe.Contains(site.Hexagon))
            {
                continue;
            }
            int lacks = MissingDots(site);
            if (lacks > 0 && (nearest is null || origin.DistanceTo(site.Hexagon) < origin.DistanceTo(nearest.Hexagon)))
            {
                nearest = site;
                missing = lacks;
            }
        }
        return nearest?.Hexagon;
    }

    private Hexagon? NearestOwnBuildings(Hexagon origin)
    {
        Site? nearest = null;
        foreach (Site site in _ordered)
        {
            if (site.Hexagon == origin || site.Compound.IsEmpty || _unsafe.Contains(site.Hexagon))
            {
                continue;
            }
            if (nearest is null || origin.DistanceTo(site.Hexagon) < origin.DistanceTo(nearest.Hexagon))
            {
                nearest = site;
            }
        }
        return nearest?.Hexagon;
    }

    /// <summary>
    /// The nearest hexagon worth a plane that nobody stands on and no pioneer goes to, the one
    /// with more matter among equally near ones.
    /// </summary>
    private Hexagon? NearestToClaim(Hexagon origin)
    {
        Hexagon? nearest = null;
        foreach (Hexagon hexagon in _terrain.Hexagons)
        {
            if (_claimed.Contains(hexagon) || !IsToClaim(hexagon) || Foreign(hexagon) > 0 || IsThreatened(hexagon))
            {
                continue;
            }
            if (nearest is not Hexagon known ||
                origin.DistanceTo(hexagon) < origin.DistanceTo(known) ||
                (origin.DistanceTo(hexagon) == origin.DistanceTo(known) && Remaining(hexagon) > Remaining(known)))
            {
                nearest = hexagon;
            }
        }
        return nearest;
    }

    /// <summary>
    /// A hexagon worth a plane that nobody has built on.
    /// </summary>
    private bool IsToClaim(Hexagon hexagon)
    {
        if (!_settings.HexagonSettings[hexagon].IsBuildable || Remaining(hexagon) <= _constructionPrices.Plane)
        {
            return false;
        }
        foreach (PlayerState player in _state.PlayerStates.Values)
        {
            if (player.Compounds.TryGetValue(hexagon, out Compound compound) && !compound.IsEmpty)
            {
                return false;
            }
        }
        return !_sites.TryGetValue(hexagon, out Site? site) || (site.Constructions.IsEmpty && site.Construct.IsEmpty);
    }

    // ---------------------------------------------------------------- orders

    private void Purchase()
    {
        int income = Income();
        switch (_plan.Effort)
        {
            case Effort.Both:
                int reserve = OrderPlanes();
                OrderDots();
                OrderAxes(income);
                OrderResearch(reserve);
                OrderFighters(reserve);
                OrderTrainingBuilding(reserve);
                break;
            default:
                OrderPlanes();
                OrderFighters(0);
                OrderAxes(income);
                OrderTrainingBuilding(0);
                OrderResearch(0);
                OrderDots();
                break;
        }
    }

    private int Income()
    {
        int income = 0;
        foreach (Site site in _ordered)
        {
            if (IsHarvest(site))
            {
                income += Harvest.Of(_settings, site.Hexagon, site.Staying, site.Compound, Compound.Empty, Remaining(site.Hexagon)).Matter;
            }
        }
        return income;
    }

    /// <summary>
    /// A plane wherever a pioneer waits. Gives the matter the planes still cost that could not
    /// be ordered: of the pioneers that wait without the matter, and of the ones on their way.
    /// </summary>
    private int OrderPlanes()
    {
        int planes = 0;
        foreach (Trek trek in _treks)
        {
            planes++;
            if (!_sites.TryGetValue(trek.Target, out Site? site) ||
                site.Staying.Dot <= 0 ||
                !site.Construct.IsEmpty ||
                !IsToClaim(trek.Target) ||
                Occupancy.FreeDots(site.Staying, site.Constructions + site.Construct) <= 0 ||
                _matter < _constructionPrices.Plane)
            {
                continue;
            }
            site.Construct += Compound.FromBuilding(Building.Plane, 1);
            _matter -= _constructionPrices.Plane;
            planes--;
        }
        return planes * _constructionPrices.Plane;
    }

    /// <summary>
    /// An axis ordered now gives its space after its construction. If the space the player has
    /// and the pending buildings give does not cover what it trains until then and one turn
    /// more, it orders axes.
    /// </summary>
    private void OrderAxes(int income)
    {
        int duration = _settings.ConstructionDuration.Axis;
        int axisSpace = Occupancy.ProvidedSpace(_settings, _player.UpgradeLevels, Compound.FromBuilding(Building.Axis, 1));
        if (axisSpace <= 0)
        {
            return;
        }
        double space = 0;
        double matter = 0;
        Compound pending = Compound.Empty;
        foreach (Site site in _ordered)
        {
            pending += site.Constructions + site.Construct;
            Army slots = Occupancy.TrainingSlots(site.Compound);
            foreach (Unit unit in Combat.CounteringUnits)
            {
                if (Weight(unit, slots[unit]) <= 0)
                {
                    continue;
                }
                double perTurn = (double)slots[unit] / Math.Max(1, (int)_settings.TrainingDuration[unit]);
                space += perTurn * _settings.RequiredSpace[unit];
                matter += perTurn * _trainingPrices[unit];
            }
            if (slots.Dot > 0)
            {
                double dots = Math.Min((double)slots.Dot / Math.Max(1, (int)_settings.TrainingDuration.Dot), Math.Max(0, MissingDots(site) + site.Train.Dot));
                space += dots * _settings.RequiredSpace.Dot;
                matter += dots * _trainingPrices.Dot;
            }
        }
        double affordable = income + (double)_matter / Math.Max(1, duration);
        double consumption = matter > affordable ? space * affordable / matter : space;
        if (consumption <= 0)
        {
            return;
        }
        double left = _space + Occupancy.ProvidedSpace(_settings, _player.UpgradeLevels, pending) - consumption * (duration + 1);
        int axes = left >= 0 ? 0 : (int)Math.Ceiling(-left / axisSpace);
        for (int i = 0; i < axes; i++)
        {
            if (!Construct(Building.Axis, 0))
            {
                return;
            }
        }
    }

    /// <summary>
    /// Every hexagon with a plane trains the harvesters it lacks; a plane with enough of them
    /// trains for the hexagons that lack some, and the dots walk there.
    /// </summary>
    private void OrderDots()
    {
        bool any = false;
        int missing = 0;
        foreach (Site site in _ordered)
        {
            any |= site.Army.Dot > 0 || site.Trainings.Dot > 0;
            if (IsHarvestOrWillBe(site))
            {
                Train(site, Unit.Dot, MissingDots(site), 0);
                missing += MissingDots(site);
            }
            else
            {
                missing -= SpareDots(site);
            }
        }
        foreach (Site site in _ordered)
        {
            if (missing <= 0)
            {
                break;
            }
            if (!_unsafe.Contains(site.Hexagon))
            {
                missing -= Train(site, Unit.Dot, missing, 0);
            }
        }
        if (any)
        {
            return;
        }
        // Without a dot nothing is built ever again.
        foreach (Site site in _ordered)
        {
            if (Train(site, Unit.Dot, 1, 0) > 0)
            {
                return;
            }
        }
    }

    private void OrderResearch(int reserve)
    {
        if (_plan.Research is not Upgrade upgrade ||
            _settings.NextUpgradeLevel(upgrade, _player.UpgradeLevels.GetValueOrDefault(upgrade)) is not { } level ||
            level.Cost > _matter - reserve ||
            _player.Researches.Values.Any(x => x.Upgrade == upgrade))
        {
            return;
        }
        foreach (Site site in _ordered)
        {
            if (site.Research ||
                !Occupancy.HoldsResearch(site.Army) ||
                site.Staying.Dot + site.ArrivingDots <= 0 ||
                !_settings.HexagonSettings[site.Hexagon].ResearchableUpgrades.Contains(upgrade))
            {
                continue;
            }
            site.ResearchOrder = upgrade;
            _matter -= level.Cost;
            return;
        }
    }

    /// <summary>
    /// How much of the fighting type the player wants: its weight in the mix, and where every
    /// building counts, one for a type the player has a building for.
    /// </summary>
    private int Weight(Unit unit, int slots)
    {
        int weight = _plan.Mix[unit];
        return weight > 0 || !_plan.EveryBuilding || slots <= 0 ? weight : 1;
    }

    /// <summary>
    /// Fighting units for the free training buildings, the type first the army has least of,
    /// measured by the mix.
    /// </summary>
    private void OrderFighters(int reserve)
    {
        Army have = Army.Empty;
        foreach (Site site in _ordered)
        {
            have += site.Army + site.Trainings + site.Train;
        }
        while (true)
        {
            Site? best = null;
            Unit bestUnit = default;
            double bestShare = double.MaxValue;
            foreach (Site site in _ordered)
            {
                if (site.Compound.IsEmpty || _unsafe.Contains(site.Hexagon))
                {
                    continue;
                }
                Army free = Occupancy.FreeTrainingSlots(site.Compound, site.Trainings + site.Train);
                foreach (Unit unit in Combat.CounteringUnits)
                {
                    int weight = free[unit] <= 0 ? 0 : Weight(unit, free[unit]);
                    if (weight <= 0)
                    {
                        continue;
                    }
                    double share = (double)have[unit] / weight;
                    if (share < bestShare)
                    {
                        best = site;
                        bestUnit = unit;
                        bestShare = share;
                    }
                }
            }
            if (best is null || Train(best, bestUnit, 1, reserve) <= 0)
            {
                return;
            }
            have = have.AddUnit(bestUnit, 1);
        }
    }

    /// <summary>
    /// A training building for a type of the mix the player has none for. Else one more of the
    /// type the mix has least of, once all of them are busy and the matter left still pays the
    /// building and a unit from it: then the buildings there cannot spend what comes in. A plan
    /// with decoys builds one of every type before a second one of any.
    /// </summary>
    private void OrderTrainingBuilding(int reserve)
    {
        Compound buildings = Compound.Empty;
        Army free = Army.Empty;
        bool pending = false;
        foreach (Site site in _ordered)
        {
            Compound coming = site.Constructions + site.Construct;
            buildings += site.Compound + coming;
            free += Occupancy.FreeTrainingSlots(site.Compound, site.Trainings + site.Train);
            pending |= !(Occupancy.TrainingSlots(coming) with { Dot = 0 }).IsEmpty;
        }
        Army slots = Occupancy.TrainingSlots(buildings);
        Unit? wanted = null;
        double least = double.MaxValue;
        bool busy = true;
        foreach (Unit unit in Combat.CounteringUnits)
        {
            if (_plan.Mix[unit] <= 0)
            {
                continue;
            }
            busy &= free[unit] <= 0;
            double share = (double)slots[unit] / _plan.Mix[unit];
            if (share < least)
            {
                wanted = unit;
                least = share;
            }
        }
        if (wanted is not Unit type)
        {
            return;
        }
        Building building = GameSettings.TrainingBuilding(type);
        if (slots[type] <= 0)
        {
            Construct(building, reserve);
            return;
        }
        if (_plan.Decoy)
        {
            foreach (Unit unit in Combat.CounteringUnits)
            {
                if (slots[unit] <= 0)
                {
                    Construct(GameSettings.TrainingBuilding(unit), reserve);
                    return;
                }
            }
        }
        if (busy && !pending && _matter - reserve >= _constructionPrices[building] + _trainingPrices[type])
        {
            Construct(building, reserve);
        }
    }

    /// <summary>
    /// Trains up to the number of units on the site, as far as its buildings, the space and the
    /// matter beyond the reserve allow. Gives the number trained.
    /// </summary>
    private int Train(Site site, Unit unit, int wanted, int reserve)
    {
        if (wanted <= 0)
        {
            return 0;
        }
        int count = Math.Min(wanted, Occupancy.FreeTrainingSlots(site.Compound, site.Trainings + site.Train)[unit]);
        int price = _trainingPrices[unit];
        int space = _settings.RequiredSpace[unit];
        if (price > 0)
        {
            count = Math.Min(count, Math.Max(0, _matter - reserve) / price);
        }
        if (space > 0)
        {
            count = Math.Min(count, Math.Max(0, _space) / space);
        }
        if (count <= 0 || _space < 0)
        {
            return 0;
        }
        site.Train = site.Train.AddUnit(unit, (short)count);
        _matter -= count * price;
        _space -= count * space;
        return count;
    }

    /// <summary>
    /// Starts the building where a dot is free for it: at home first, else on the own hexagon
    /// with the most buildings. Whether it was ordered.
    /// </summary>
    private bool Construct(Building building, int reserve)
    {
        int price = _constructionPrices[building];
        if (_matter - reserve < price)
        {
            return false;
        }
        Site? best = null;
        foreach (Site site in _ordered)
        {
            if (site.Compound.IsEmpty ||
                _unsafe.Contains(site.Hexagon) ||
                !_settings.HexagonSettings[site.Hexagon].IsBuildable ||
                Occupancy.FreeDots(site.Staying, site.Constructions + site.Construct) <= 0)
            {
                continue;
            }
            if (site.Hexagon == _home)
            {
                best = site;
                break;
            }
            if (best is null || site.Compound.Sum() > best.Compound.Sum())
            {
                best = site;
            }
        }
        if (best is null)
        {
            return false;
        }
        best.Construct += Compound.FromBuilding(building, 1);
        _matter -= price;
        return true;
    }

    // ---------------------------------------------------------------- helpers

    private static Army Fighters(Army army)
    {
        return army with { Dot = 0 };
    }

    /// <summary>
    /// The units of everybody else on the hexagon, neutral ones too.
    /// </summary>
    private int Foreign(Hexagon hexagon)
    {
        int units = _state.NeutralArmies.TryGetValue(hexagon, out Army neutral) ? neutral.Total : 0;
        foreach ((string playerId, PlayerState player) in _state.PlayerStates)
        {
            if (playerId != _playerId && player.Armies.TryGetValue(hexagon, out Army army))
            {
                units += army.Total;
            }
        }
        return units;
    }

    private bool HasOpponentBuildings(Hexagon hexagon)
    {
        foreach ((string playerId, PlayerState player) in _state.PlayerStates)
        {
            if (playerId != _playerId && player.Compounds.TryGetValue(hexagon, out Compound compound) && !compound.IsEmpty)
            {
                return true;
            }
        }
        return false;
    }

    private Hexagon? NearestOpponentBuildings(Hexagon origin)
    {
        Hexagon? nearest = null;
        foreach (Hexagon hexagon in _terrain.Hexagons)
        {
            if (HasOpponentBuildings(hexagon) && (nearest is not Hexagon known || origin.DistanceTo(hexagon) < origin.DistanceTo(known)))
            {
                nearest = hexagon;
            }
        }
        return nearest;
    }

    /// <summary>
    /// The hexagon the whole army reaches this turn that lies nearest to the target, or null if
    /// none brings it closer. A hexagon without units of anybody else comes first; the target
    /// counts as one. An army that must stay clear takes no other, and where none brings it
    /// closer it takes the first step of the shortest way around the units of others.
    /// </summary>
    private Hexagon? Step(Hexagon origin, Hexagon target, Army army, bool mustBeClear)
    {
        int distance = origin.DistanceTo(target);
        Hexagon? best = null;
        int bestDistance = distance;
        bool bestClear = false;
        foreach (Hexagon step in _terrain.Reachable(origin, army))
        {
            int stepDistance = step.DistanceTo(target);
            if (stepDistance >= distance)
            {
                continue;
            }
            bool clear = Foreign(step) == 0 || (step == target && !mustBeClear);
            if (mustBeClear && !clear)
            {
                continue;
            }
            if (best is null || (clear && !bestClear) || (clear == bestClear && stepDistance < bestDistance))
            {
                best = step;
                bestDistance = stepDistance;
                bestClear = clear;
            }
        }
        return best is null && mustBeClear && distance > 1 ? Detour(origin, target, army) : best;
    }

    /// <summary>
    /// The first step of the shortest way to the target over hexagons without units of anybody
    /// else, or null if there is none.
    /// </summary>
    private Hexagon? Detour(Hexagon origin, Hexagon target, Army army)
    {
        if (Foreign(target) > 0)
        {
            return null;
        }
        // Searched from the target, so that the first hexagon found next to the origin is the step.
        Dictionary<Hexagon, int> distances = new() { { target, 0 } };
        Queue<Hexagon> open = new();
        open.Enqueue(target);
        while (open.Count > 0)
        {
            Hexagon current = open.Dequeue();
            foreach (Hexagon next in _terrain.Reachable(current, army))
            {
                if (next == origin)
                {
                    return current;
                }
                if (Foreign(next) == 0 && distances.TryAdd(next, distances[current] + 1))
                {
                    open.Enqueue(next);
                }
            }
        }
        return null;
    }

    private void Move(Site site, Hexagon destination, Army army)
    {
        site.Leaving += army;
        site.Moves ??= [];
        int joined = site.Moves.FindIndex(x => x.Destination == destination);
        if (joined >= 0)
        {
            site.Moves[joined] = site.Moves[joined] with { Army = site.Moves[joined].Army + army };
        }
        else
        {
            site.Moves.Add(new MovementOrder() { Destination = destination, Army = army });
        }
        if (army.Dot > 0)
        {
            At(destination).ArrivingDots += army.Dot;
        }
    }

    private Dictionary<Hexagon, Command> Build()
    {
        Dictionary<Hexagon, Command> commands = [];
        foreach (Site site in _sites.Values)
        {
            if (site.Train.IsEmpty && site.Construct.IsEmpty && site.ResearchOrder is null && site.Moves is null)
            {
                continue;
            }
            commands.Add(site.Hexagon, new Command()
            {
                Training = site.Train,
                Construction = site.Construct,
                Research = site.ResearchOrder,
                Movements = site.Moves is null ? [] : [.. site.Moves]
            });
        }
        return commands;
    }

    /// <summary>
    /// Fighting units of an opponent the player sees.
    /// </summary>
    private readonly record struct Threat(string PlayerId, Hexagon Hexagon, Army Fighters);

    /// <summary>
    /// What the player has on one hexagon and what it ordered there so far this turn.
    /// </summary>
    private sealed class Site(Hexagon hexagon)
    {
        public Hexagon Hexagon { get; } = hexagon;
        public Army Army;
        public Compound Compound;
        public Army Trainings;
        public Compound Constructions;
        public bool Research;
        public Army Train;
        public Compound Construct;
        public Upgrade? ResearchOrder;
        public Army Leaving;
        public List<MovementOrder>? Moves;
        public int ArrivingDots;

        /// <summary>
        /// The dots here at the end of the turn that are pioneers.
        /// </summary>
        public int Pioneers;

        public Army Staying => Army - Leaving;
    }
}
