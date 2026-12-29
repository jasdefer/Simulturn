using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Bots.Catalog.Search;

/// <summary>
/// Where the fighting units go.
/// </summary>
internal sealed partial class Steward
{
    private void MoveArmies()
    {
        if (_ownFighters.IsEmpty)
        {
            return;
        }
        // The main army is the largest group; every other group joins it.
        Hexagon main = default;
        int size = -1;
        foreach ((Hexagon hexagon, Field field) in _fields)
        {
            int fighters = field.Army.Total - field.Army.Dot;
            if (fighters > size || (fighters == size && hexagon.CompareTo(main) < 0))
            {
                size = fighters;
                main = hexagon;
            }
        }
        Army army = _fields[main].Army with { Dot = 0 };
        _attackRatio = _strategy.AttackRatio;
        if (IsRuined())
        {
            _attackRatio = Math.Min(_attackRatio, _strategy.RuinRatio);
        }
        Hexagon? threatened = Threatened(main);
        if (threatened == main)
        {
            threatened = Neighbor(main, army) ?? threatened;
        }
        if (Fields() < WantedFields())
        {
            _escorted = army;
        }
        Hexagon goal = _intent.Goal?.Hexagon ?? threatened ?? Target(main, army) ?? Escort(main, army) ?? Rally();
        Hexagon step = _intent.March is Hexagon march && march.DistanceTo(main) <= 1 ? march : Step(main, goal, army);
        foreach ((Hexagon hexagon, Field field) in _fields)
        {
            Army fighters = field.Army with { Dot = 0 };
            if (fighters.IsEmpty)
            {
                continue;
            }
            if (hexagon != main && Defended(hexagon, fighters) is Hexagon defended)
            {
                Hexagon there = Step(hexagon, defended, fighters);
                if (there != hexagon)
                {
                    _commands.Move(hexagon, there, fighters);
                }
                continue;
            }
            Hexagon next = hexagon == main ? step : Step(hexagon, step, fighters);
            if (hexagon != main && next != hexagon && !IsSafe(next, next == step ? fighters + army : fighters))
            {
                continue;
            }
            if (next != hexagon)
            {
                if (hexagon == main && field.FreeDots > 0 && IsIdle())
                {
                    // Dots without a field to work on are worth more in the fight.
                    fighters += new Army() { Dot = (short)field.FreeDots };
                    field.FreeDots = 0;
                }
                _commands.Move(hexagon, next, fighters);
            }
        }
        if (IsIdle())
        {
            foreach ((Hexagon hexagon, Field field) in _fields.ToList())
            {
                if (hexagon == main || hexagon == step || field.FreeDots <= 0)
                {
                    continue;
                }
                Army dots = new() { Dot = (short)field.FreeDots };
                Hexagon next = Step(hexagon, step, dots);
                if (next != hexagon && IsSafe(next, next == step ? dots + army : dots))
                {
                    _commands.Move(hexagon, next, dots);
                    field.FreeDots = 0;
                }
            }
        }
    }

    /// <summary>
    /// The own buildings nearby that a small force of an opponent is about to reach and the group beats with the dots there.
    /// </summary>
    private Hexagon? Defended(Hexagon from, Army group)
    {
        Hexagon? best = null;
        foreach ((Hexagon hexagon, Field field) in _fields)
        {
            int distance = from.DistanceTo(hexagon);
            if (field.Buildings.IsEmpty || distance > _strategy.DefenseRange || (best is Hexagon other && (distance > from.DistanceTo(other) || (distance == from.DistanceTo(other) && hexagon.CompareTo(other) > 0))))
            {
                continue;
            }
            Army attackers = EnemiesWithin(hexagon, 1, false);
            if (!attackers.IsEmpty && Ratio(group + new Army() { Dot = field.Army.Dot }, attackers) >= _strategy.ThreatRatio)
            {
                best = hexagon;
            }
        }
        return best;
    }

    /// <summary>
    /// Whether there is nothing left to harvest for the player, neither on its fields nor on one it could settle.
    /// </summary>
    private bool IsIdle()
    {
        foreach (Field field in _fields.Values)
        {
            if (field.HasPlane && field.Matter > 0)
            {
                return false;
            }
        }
        return !IsMatterLeft() || _matter < Costs.Construction(_settings, Building.Plane).Matter;
    }

    private double _attackRatio;

    /// <summary>
    /// Whether the player will never earn anything again while an opponent does: time only works against it.
    /// </summary>
    private bool IsRuined()
    {
        if (_matter >= Costs.Construction(_settings, Building.Plane).Matter && _dots > 0)
        {
            return false;
        }
        foreach (Field field in _fields.Values)
        {
            if (field.HasPlane && field.Matter > 0 && _dots + _trainingDots > 0)
            {
                return false;
            }
        }
        foreach ((Hexagon hexagon, Compound compound) in _enemyBuildings)
        {
            if (compound.Plane > 0 && _state.RemainingMatter.GetValueOrDefault(hexagon) > _strategy.FieldWorth)
            {
                return true;
            }
        }
        return false;
    }

    private Army _escorted;

    /// <summary>
    /// The hexagon for the next plane, when the army can hold it: the army goes ahead of the dots.
    /// </summary>
    private Hexagon? Escort(Hexagon main, Army army)
    {
        return Fields() < WantedFields() && army.Total >= _strategy.EscortSize && Claim() is Hexagon claim ? claim : null;
    }

    /// <summary>
    /// Whether fighting units of an opponent keep the player from settling on the hexagon.
    /// </summary>
    private bool IsContested(Hexagon hexagon)
    {
        Army near = EnemiesWithin(hexagon, 1, false);
        if (near.IsEmpty)
        {
            return false;
        }
        return _escorted.Total < _strategy.EscortSize || Ratio(_escorted, EnemiesWithin(hexagon, 2, false)) < _strategy.EscortRatio;
    }

    /// <summary>
    /// The largest army of an opponent next to the main army that the main army beats.
    /// </summary>
    private Hexagon? Neighbor(Hexagon main, Army army)
    {
        Hexagon? best = null;
        int most = 0;
        foreach ((_, Hexagon hexagon, Army enemy) in _enemies)
        {
            int fighters = enemy.Total - enemy.Dot;
            if (hexagon.DistanceTo(main) != 1 || fighters < most || fighters == 0 || (fighters == most && hexagon.CompareTo(best!.Value) > 0))
            {
                continue;
            }
            if (Ratio(army, EnemiesWithin(hexagon, 1, true)) >= Math.Min(_attackRatio, _strategy.NeighborRatio))
            {
                best = hexagon;
                most = fighters;
            }
        }
        return best;
    }

    /// <summary>
    /// Where the main army of the player stands, null without one.
    /// </summary>
    public static Hexagon? MainArmy(PlayerState player)
    {
        Hexagon? main = null;
        int size = 0;
        foreach ((Hexagon hexagon, Army army) in player.Armies)
        {
            int fighters = army.Total - army.Dot;
            if (fighters > size || (fighters == size && main is Hexagon other && hexagon.CompareTo(other) < 0))
            {
                size = fighters;
                main = hexagon;
            }
        }
        return main;
    }

    /// <summary>
    /// How strong the main army is on the hexagon against everything that can be there next turn.
    /// </summary>
    public static double StrengthAt(GameState state, string playerId, Strategy strategy, Hexagon hexagon)
    {
        Steward steward = new(state, playerId, new Intent(strategy), null);
        steward.Survey();
        Army army = MainArmy(steward._me) is Hexagon main ? steward._me.Armies[main] with { Dot = 0 } : Army.Empty;
        return steward.Strength(hexagon, army);
    }

    private double Strength(Hexagon hexagon, Army army)
    {
        Army attackers = EnemiesWithin(hexagon, 1, true);
        if (attackers.IsEmpty)
        {
            return double.PositiveInfinity;
        }
        Army company = army;
        foreach ((Hexagon other, Field field) in _fields)
        {
            int distance = other.DistanceTo(hexagon);
            if (distance == 0)
            {
                company += new Army() { Dot = field.Army.Dot };
            }
            Army fighters = field.Army with { Dot = 0 };
            if (distance <= 1 && fighters != army)
            {
                company += fighters;
            }
        }
        return Ratio(company, attackers);
    }

    /// <summary>
    /// Whether the group stands its ground on the hexagon against every opponent that can be there next turn.
    /// </summary>
    private bool IsSafe(Hexagon hexagon, Army group)
    {
        Army attackers = EnemiesWithin(hexagon, 1, false);
        return attackers.IsEmpty || Ratio(group, attackers) >= _strategy.SafeRatio;
    }

    /// <summary>
    /// The own buildings an army of an opponent is about to reach and the main army can hold.
    /// </summary>
    private Hexagon? Threatened(Hexagon main)
    {
        Hexagon? best = null;
        int bestDistance = int.MaxValue;
        foreach ((Hexagon hexagon, Field field) in _fields)
        {
            if (field.Buildings.IsEmpty)
            {
                continue;
            }
            Army attackers = EnemiesWithin(hexagon, 1, false);
            if (attackers.IsEmpty)
            {
                continue;
            }
            Army defenders = new Army() { Dot = field.Army.Dot };
            foreach ((Hexagon other, Field own) in _fields)
            {
                if (other.DistanceTo(hexagon) <= 1)
                {
                    defenders += own.Army with { Dot = 0 };
                }
            }
            if (Ratio(defenders, attackers) < _strategy.ThreatRatio)
            {
                continue;
            }
            int distance = main.DistanceTo(hexagon);
            if (distance < bestDistance || (distance == bestDistance && hexagon.CompareTo(best!.Value) < 0))
            {
                best = hexagon;
                bestDistance = distance;
            }
        }
        return best;
    }

    private Army EnemiesWithin(Hexagon hexagon, int range, bool dots)
    {
        Army sum = default;
        foreach ((_, Hexagon at, Army army) in _enemies)
        {
            int distance = at.DistanceTo(hexagon);
            if (distance <= range)
            {
                sum += dots && distance == 0 ? army : army with { Dot = 0 };
            }
        }
        return sum;
    }

    /// <summary>
    /// The nearest hexagon with something of an opponent that the main army beats by the ratio of the strategy.
    /// </summary>
    private Hexagon? Target(Hexagon main, Army army)
    {
        if (double.IsPositiveInfinity(_attackRatio))
        {
            return GuardTarget(main, army);
        }
        Hexagon? best = null;
        double bestScore = double.MinValue;
        // With everything on one hexagon, an army that leaves must not let a stronger force pass it on the way.
        bool isStrong = _me.Compounds.Count > 1 || Ratio(army, _enemyFighters) >= _strategy.PassingRatio;
        foreach ((Hexagon hexagon, Compound compound) in _enemyBuildings)
        {
            Consider(hexagon, _strategy.BuildingValue * Count(compound));
        }
        foreach ((_, Hexagon hexagon, Army enemy) in _enemies)
        {
            Consider(hexagon, enemy.Total - enemy.Dot + (_strategy.DotValue * enemy.Dot));
        }
        return best ?? GuardTarget(main, army);

        void Consider(Hexagon hexagon, double value)
        {
            int distance = main.DistanceTo(hexagon);
            if (!isStrong && distance > 1)
            {
                return;
            }
            double score = value / (_strategy.DistanceOffset + distance);
            if (score < bestScore || (score == bestScore && hexagon.CompareTo(best!.Value) >= 0))
            {
                return;
            }
            Army defenders = EnemiesWithin(hexagon, Math.Max(1, distance), true);
            if (Ratio(army, defenders) >= _attackRatio)
            {
                best = hexagon;
                bestScore = score;
            }
        }
    }

    /// <summary>
    /// A guard on a hexagon worth a plane, when the player wants another field and wins clearly.
    /// </summary>
    private Hexagon? GuardTarget(Hexagon main, Army army)
    {
        if (_state.NeutralArmies.IsEmpty || Fields() >= WantedFields())
        {
            return null;
        }
        Hexagon? best = null;
        int bestDistance = int.MaxValue;
        foreach ((Hexagon hexagon, Army guard) in _state.NeutralArmies)
        {
            if (_state.RemainingMatter.GetValueOrDefault(hexagon) < _strategy.FieldWorth)
            {
                continue;
            }
            int distance = main.DistanceTo(hexagon);
            if ((distance < bestDistance || (distance == bestDistance && hexagon.CompareTo(best!.Value) < 0)) && BeatsGuard(army, guard))
            {
                best = hexagon;
                bestDistance = distance;
            }
        }
        return best;
    }

    /// <summary>
    /// Whether the army takes the hexagon at a price worth it: one unit, or a small part of the army.
    /// </summary>
    private bool BeatsGuard(Army army, Army guard)
    {
        Army losses = Combat.Duel(_settings,
            new Combatant() { Army = army, UpgradeLevels = _me.UpgradeLevels },
            new Combatant() { Army = guard }).First.Losses;
        return losses.Total < army.Total && losses.Total <= Math.Max(1, army.Total * _strategy.GuardLoss);
    }

    /// <summary>
    /// The fields the player wants now: one more than the strategy says once those are full and an army can hold it.
    /// </summary>
    private int WantedFields()
    {
        return _strategy.Fields + (_dots >= _strategy.DotsForAnotherField && _ownFighters.Total >= _strategy.FightersForAnotherField ? 1 : 0);
    }

    private int Fields()
    {
        int count = 0;
        foreach (Field field in _fields.Values)
        {
            // A field that runs out before the next one could be ready no longer counts.
            if (field.HasPlane && field.Matter > _strategy.FieldWorth)
            {
                count++;
            }
        }
        return count;
    }

    /// <summary>
    /// Where the army waits: the own field nearest to the opponents.
    /// </summary>
    private Hexagon Rally()
    {
        Hexagon best = default;
        int bestDistance = int.MaxValue;
        foreach ((Hexagon hexagon, Field field) in _fields)
        {
            if (field.Buildings.IsEmpty)
            {
                continue;
            }
            int distance = 0;
            foreach ((Hexagon enemy, _) in _enemyBuildings)
            {
                distance += enemy.DistanceTo(hexagon);
            }
            if (distance < bestDistance || (distance == bestDistance && hexagon.CompareTo(best) < 0))
            {
                best = hexagon;
                bestDistance = distance;
            }
        }
        return best;
    }

    /// <summary>
    /// The next hexagon on the way. Everything moves by whole steps of the slowest type; among the
    /// hexagons nearer to the goal, one without units the group does not beat is taken where there is one.
    /// </summary>
    private Hexagon Step(Hexagon from, Hexagon to, Army army)
    {
        if (from == to)
        {
            return from;
        }
        Hexagon best = from;
        double bestCost = double.MaxValue;
        int current = from.DistanceTo(to);
        foreach (Hexagon next in from.Neighbors())
        {
            int distance = next.DistanceTo(to);
            if (distance >= current || !_settings.HexagonSettings.ContainsKey(next))
            {
                continue;
            }
            double cost = distance;
            if (next != to)
            {
                Army others = _state.NeutralArmies.GetValueOrDefault(next) + EnemiesWithin(next, 0, true);
                if (!others.IsEmpty)
                {
                    double ratio = Ratio(army, others);
                    cost += ratio >= 3 ? 0.1 : ratio > 1 ? 1 : 100;
                }
            }
            if (cost < bestCost || (cost == bestCost && next.CompareTo(best) < 0))
            {
                best = next;
                bestCost = cost;
            }
        }
        return bestCost < 100 ? best : _strategy.Detours ? Around(from, to, army) : from;
    }

    /// <summary>
    /// The next hexagon on the shortest way around everything the group does not beat, or the one it stands on if there is no way.
    /// </summary>
    private Hexagon Around(Hexagon from, Hexagon to, Army army)
    {
        Dictionary<Hexagon, int> distances = new() { { to, 0 } };
        Queue<Hexagon> open = new([to]);
        while (!distances.ContainsKey(from) && open.TryDequeue(out Hexagon hexagon))
        {
            foreach (Hexagon next in hexagon.Neighbors())
            {
                if (!distances.ContainsKey(next) && _settings.HexagonSettings.ContainsKey(next) && (next == from || Beats(army, next)))
                {
                    distances.Add(next, distances[hexagon] + 1);
                    open.Enqueue(next);
                }
            }
        }
        // The search ends where the group stands, so every neighbor on a shortest way is known by then.
        Hexagon best = from;
        int least = int.MaxValue;
        foreach (Hexagon next in from.Neighbors())
        {
            if (distances.TryGetValue(next, out int distance) && (distance < least || (distance == least && next.CompareTo(best) < 0)))
            {
                best = next;
                least = distance;
            }
        }
        return best;
    }

    /// <summary>
    /// Whether the group beats everything that stands on the hexagon, a neutral army too.
    /// </summary>
    private bool Beats(Army army, Hexagon hexagon)
    {
        Army others = _state.NeutralArmies.GetValueOrDefault(hexagon) + EnemiesWithin(hexagon, 0, true);
        return others.IsEmpty || Ratio(army, others) > 1;
    }

    /// <summary>
    /// The strength of the own army over the strength of the other one. Nobody sees the types of
    /// an army before it fights, so the army counts partly as it is and partly as if it leaned
    /// towards the counter of the own one.
    /// </summary>
    private double Ratio(Army own, Army other)
    {
        double exact = ExactRatio(own, other);
        int fighters = other.Total - other.Dot;
        double weight = _strategy.LeanWeight;
        if (double.IsInfinity(exact) || exact <= 0 || fighters <= 0 || weight <= 0)
        {
            return exact;
        }
        // The mean of ratios: twice as strong and half as strong is as strong.
        return Math.Pow(exact, 1 - weight) * Math.Pow(ExactRatio(own, Leaning(other, own)), weight);
    }

    /// <summary>
    /// The army with half of its fighting units replaced by the counter of the most common type of the other one.
    /// </summary>
    private static Army Leaning(Army army, Army against)
    {
        Unit most = MostOf(against);
        Unit counter = Combat.CounteredBy(most) ?? most;
        Army half = Army.PerUnit(unit => unit == Unit.Dot ? army.Dot : army[unit] - (army[unit] / 2));
        return half.AddUnit(counter, (short)(army.Total - half.Total));
    }

    private static Unit MostOf(Army army)
    {
        Unit most = Unit.Triangle;
        foreach (Unit unit in _fighterTypes)
        {
            if (army[unit] > army[most])
            {
                most = unit;
            }
        }
        return most;
    }

    private double ExactRatio(Army own, Army other)
    {
        if (other.IsEmpty)
        {
            return double.PositiveInfinity;
        }
        if (own.IsEmpty)
        {
            return 0;
        }
        var duel = Combat.Duel(_settings,
            new Combatant() { Army = own, UpgradeLevels = _me.UpgradeLevels },
            new Combatant() { Army = other, UpgradeLevels = EnemyUpgrades() });
        return duel.First.Strength / Math.Max(0.01, duel.Second.Strength);
    }

    private ImmutableDictionary<Upgrade, byte>? _enemyUpgrades;

    private ImmutableDictionary<Upgrade, byte> EnemyUpgrades()
    {
        if (_enemyUpgrades is null)
        {
            _enemyUpgrades = ImmutableDictionary<Upgrade, byte>.Empty;
            foreach (string id in _state.PlayerIds)
            {
                PlayerState player = _state.PlayerStates[id];
                if (id != _playerId && !player.UpgradeLevels.IsEmpty)
                {
                    _enemyUpgrades = player.UpgradeLevels;
                }
            }
        }
        return _enemyUpgrades;
    }
}
