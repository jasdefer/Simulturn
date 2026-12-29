using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Bots.Catalog.Search;

/// <summary>
/// Where the dots go.
/// </summary>
internal sealed partial class Steward
{
    private Hexagon? _claim;
    private int _claimDistance;

    /// <summary>
    /// Dots that an army next to them would kill go out of its way: they lose a turn or two of
    /// harvest instead of their price.
    /// </summary>
    private void Flee()
    {
        foreach ((Hexagon hexagon, Field field) in _fields.ToList())
        {
            if (field.Army.Dot <= 0)
            {
                continue;
            }
            Army attackers = EnemiesWithin(hexagon, 1, false);
            if (attackers.IsEmpty)
            {
                continue;
            }
            Army defenders = Arriving(hexagon) + new Army() { Dot = field.Army.Dot };
            if (Ratio(defenders, attackers) >= _strategy.FleeRatio)
            {
                continue;
            }
            field.IsThreatened = true;
            if (field.FreeDots <= 0)
            {
                continue;
            }
            Hexagon? best = null;
            double bestScore = 0;
            foreach (Hexagon next in hexagon.Neighbors())
            {
                if (!_settings.HexagonSettings.ContainsKey(next) || _state.NeutralArmies.ContainsKey(next))
                {
                    continue;
                }
                Army there = EnemiesWithin(next, 1, false);
                Army company = Arriving(next) + new Army() { Dot = (short)(field.FreeDots + On(next).Army.Dot) };
                double score = there.IsEmpty ? 10 : 5 * Math.Min(1, Ratio(company, there));
                score += EnemiesWithin(next, 0, true).IsEmpty ? 0 : -8;
                score += On(next).HasPlane ? 2 : 0;
                score -= there.Total * 0.1;
                if (score > bestScore || (score == bestScore && best is Hexagon other && next.CompareTo(other) < 0))
                {
                    best = next;
                    bestScore = score;
                }
            }
            if (best is Hexagon refuge)
            {
                _commands.Move(hexagon, refuge, new Army() { Dot = (short)field.FreeDots });
                field.FreeDots = 0;
            }
        }
    }

    /// <summary>
    /// Dots driven from a field go back together once they beat what holds it: with nothing but
    /// waiting nobody else would ever free it.
    /// </summary>
    private void Retake()
    {
        foreach ((Hexagon hexagon, Field held) in _fields.ToList())
        {
            if (!held.HasPlane || held.Matter <= 0 || held.Army.Dot > 0)
            {
                continue;
            }
            Army occupiers = EnemiesWithin(hexagon, 1, true);
            if (occupiers.IsEmpty)
            {
                continue;
            }
            Army force = Arriving(hexagon);
            foreach ((Hexagon other, Field field) in _fields)
            {
                if (other.DistanceTo(hexagon) <= 1 && !field.HasPlane)
                {
                    force += new Army() { Dot = (short)Math.Max(0, field.FreeDots) };
                }
            }
            bool isStrong = Ratio(force, occupiers) >= _strategy.RetakeRatio;
            foreach ((Hexagon other, Field field) in _fields.ToList())
            {
                int distance = other.DistanceTo(hexagon);
                if (field.HasPlane || field.FreeDots <= 1 || distance == 0 || distance > 3 || (distance == 1 && !isStrong))
                {
                    continue;
                }
                // Those further away come near first, so that all strike in the same turn.
                Army dots = new() { Dot = (short)field.FreeDots };
                Hexagon next = Step(other, hexagon, dots);
                if (next != other && (next == hexagon || IsSafe(next, dots)))
                {
                    _commands.Move(other, next, dots);
                    field.FreeDots = 0;
                }
            }
        }
    }

    /// <summary>
    /// The own fighting units on the hexagon after the movements entered so far.
    /// </summary>
    private Army Arriving(Hexagon hexagon)
    {
        Army army = _fields.TryGetValue(hexagon, out Field? field) ? field.Army with { Dot = 0 } : Army.Empty;
        foreach ((Hexagon origin, Command command) in _commands.Commands)
        {
            foreach (MovementOrder movement in command.Movements)
            {
                if (movement.Destination == hexagon)
                {
                    army += movement.Army with { Dot = 0 };
                }
                if (origin == hexagon)
                {
                    army -= movement.Army with { Dot = 0 };
                }
            }
        }
        return army;
    }

    /// <summary>
    /// One dot goes to the post and stays there: a dot already on the way, else one no field needs.
    /// </summary>
    private void MoveScout()
    {
        if (_post is not Hexagon post)
        {
            return;
        }
        Hexagon? best = null;
        foreach ((Hexagon hexagon, Field field) in _fields)
        {
            if (field.FreeDots <= 0 || (field.HasPlane && field.FreeDots < Math.Min(field.Wanted, _strategy.DotsBeforeALookout)))
            {
                continue;
            }
            if (best is not Hexagon other || hexagon.DistanceTo(post) < other.DistanceTo(post) ||
                (hexagon.DistanceTo(post) == other.DistanceTo(post) && hexagon.CompareTo(other) < 0))
            {
                best = hexagon;
            }
        }
        if (best is not Hexagon from)
        {
            return;
        }
        if (from != post)
        {
            MoveDots(from, post, 1);
        }
        else
        {
            _fields[post].FreeDots--;
        }
    }

    private void MoveDots()
    {
        List<(Hexagon Hexagon, int Missing)> goals = [];
        if (Fields() < WantedFields())
        {
            _claim = Claim();
            if (_claim is Hexagon claim && On(claim).FreeDots <= 0)
            {
                Field? nearest = null;
                Hexagon from = default;
                foreach ((Hexagon hexagon, Field field) in _fields)
                {
                    if (field.FreeDots > 0 && (nearest is null || hexagon.DistanceTo(claim) < from.DistanceTo(claim) || (hexagon.DistanceTo(claim) == from.DistanceTo(claim) && hexagon.CompareTo(from) < 0)))
                    {
                        nearest = field;
                        from = hexagon;
                    }
                }
                if (nearest is not null)
                {
                    _claimDistance = from.DistanceTo(claim);
                    int plane = Costs.Construction(_settings, Building.Plane).Matter;
                    if (_matter + (_income * _claimDistance / 2) >= plane)
                    {
                        MoveDots(from, claim, 1);
                    }
                }
            }
        }
        foreach ((Hexagon hexagon, Field field) in _fields)
        {
            int missing = field.Wanted + Count(field.Constructions) - field.Army.Dot - field.Trainings.Dot;
            if (field.HasPlane && missing > 0 && !field.IsThreatened && (field.Army.Dot > 0 || EnemiesWithin(hexagon, 1, false).IsEmpty))
            {
                goals.Add((hexagon, missing));
            }
        }
        if (goals.Count == 0)
        {
            return;
        }
        goals.Sort((x, y) => x.Hexagon.CompareTo(y.Hexagon));
        List<Hexagon> sources = [];
        foreach ((Hexagon hexagon, Field field) in _fields)
        {
            if (field.FreeDots > 0 && hexagon != _claim && field.FreeDots > field.Wanted)
            {
                sources.Add(hexagon);
            }
        }
        sources.Sort((x, y) => _fields[x].Wanted != _fields[y].Wanted ? _fields[x].Wanted.CompareTo(_fields[y].Wanted) : x.CompareTo(y));
        foreach (Hexagon source in sources)
        {
            Field field = _fields[source];
            int surplus = field.FreeDots - field.Wanted;
            while (surplus > 0)
            {
                int best = -1;
                for (int i = 0; i < goals.Count; i++)
                {
                    if (goals[i].Missing > 0 && (best < 0 || source.DistanceTo(goals[i].Hexagon) < source.DistanceTo(goals[best].Hexagon)))
                    {
                        best = i;
                    }
                }
                if (best < 0)
                {
                    break;
                }
                int count = Math.Min(surplus, goals[best].Missing);
                surplus -= count;
                goals[best] = goals[best] with { Missing = goals[best].Missing - count };
                MoveDots(source, goals[best].Hexagon, count);
            }
        }
    }

    private void MoveDots(Hexagon from, Hexagon to, int count)
    {
        Army army = new() { Dot = (short)count };
        Hexagon step = Step(from, to, army);
        if (step == from || !_state.NeutralArmies.GetValueOrDefault(step).IsEmpty)
        {
            return;
        }
        _commands.Move(from, step, army);
        _fields[from].FreeDots -= count;
    }

    /// <summary>
    /// The hexagon for the next plane: with matter, free, near the own fields and far from the opponents.
    /// </summary>
    private Hexagon? Claim()
    {
        Hexagon? best = null;
        double bestScore = double.MinValue;
        foreach (Hexagon hexagon in RichHexagons(_settings))
        {
            int matter = _state.RemainingMatter[hexagon];
            if (matter < _strategy.FieldWorth ||
                (_fields.TryGetValue(hexagon, out Field? field) && field.HasPlane) ||
                _state.NeutralArmies.ContainsKey(hexagon) ||
                IsContested(hexagon))
            {
                continue;
            }
            int own = int.MaxValue;
            foreach ((Hexagon other, Field held) in _fields)
            {
                if (held.HasPlane || held.FreeDots > 0)
                {
                    own = Math.Min(own, other.DistanceTo(hexagon));
                }
            }
            int enemy = int.MaxValue;
            foreach ((Hexagon other, _) in _enemyBuildings)
            {
                enemy = Math.Min(enemy, other.DistanceTo(hexagon));
            }
            if (enemy == 0)
            {
                continue;
            }
            double score = Math.Min(3, enemy) - (own * 1.5) + (Math.Min(matter, 10000) / 10000.0);
            if (score > bestScore || (score == bestScore && hexagon.CompareTo(best!.Value) < 0))
            {
                best = hexagon;
                bestScore = score;
            }
        }
        return best;
    }
}
