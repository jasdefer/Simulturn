using Simulturn.Core.Assessment;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Bots.Catalog.Rules;

internal enum TargetKind
{
    Defense,
    EnemyArmy,
    Guard,
    Buildings,
    Explore
}

internal readonly record struct Target(Hexagon Hexagon, TargetKind Kind);

/// <summary>
/// Where the fighting units go. Every turn the bot gathers its targets: own hexagons an opponent
/// can reach, armies of opponents in sight, neutral guards on hexagons worth a plane, known
/// buildings of opponents, and without a known building a hexagon to explore. It hands them to
/// its armies in the order of <see cref="RuleBotOptions.TargetOrder"/>; every target gets at most
/// one group and every group one target. A group is the smallest part of an army that wins there,
/// a defense at all, everything else clearly (<see cref="RuleBotOptions.AttackSurvivorShare"/>),
/// and that leaves the rest of the army safe where it stands. So an army splits only where it is
/// far stronger and goes together otherwise. Whatever is left waits at <see cref="Situation.Position"/>.
/// An opponent can always move, so a group must win against everything that can reach the hexagon,
/// a neutral army never moves. When the bot can never earn again (<see cref="IsFinale"/>),
/// everything attacks, the dots too.
/// </summary>
internal static class ArmyMoves
{
    public static void Move(Situation situation, Knowledge knowledge, OpponentModel opponents, CommandsBuilder commands, Scout? scout, RuleBotOptions options, Random random)
    {
        Forces forces = new(situation, knowledge, opponents, options, random);
        PossibleOrders possible = Orders.Possible(situation.View, commands.Commands);
        if (IsFinale(situation, knowledge, opponents, commands, scout))
        {
            Finale(forces, commands, possible);
            return;
        }

        Dictionary<Hexagon, Army> free = [];
        foreach (Hexagon hexagon in possible.PerHexagon.Keys.Order())
        {
            Army army = possible.On(hexagon).Movable with { Dot = 0 };
            if (!army.IsEmpty)
            {
                free.Add(hexagon, army);
            }
        }
        if (free.Count == 0)
        {
            return;
        }

        foreach (Target target in Targets(forces, free, scout))
        {
            foreach (Hexagon source in free.Keys.Order().OrderBy(target.Hexagon.DistanceTo).ToList())
            {
                if (Group(forces, source, free[source], target) is not Army group)
                {
                    continue;
                }
                Send(forces, commands, source, target.Hexagon, group, target.Kind == TargetKind.Defense ? 0 : options.AttackSurvivorShare);
                free[source] -= group;
                if (free[source].IsEmpty)
                {
                    free.Remove(source);
                }
                break;
            }
        }

        Hexagon position = situation.Position();
        foreach (Hexagon source in free.Keys.Order())
        {
            Send(forces, commands, source, position, free[source], options.AttackSurvivorShare);
        }
    }

    private static IEnumerable<Target> Targets(Forces forces, Dictionary<Hexagon, Army> free, Scout? scout)
    {
        List<Target> targets = [.. Candidates(forces, free, scout).DistinctBy(x => x.Hexagon)];
        int Distance(Target target) => free.Keys.Min(target.Hexagon.DistanceTo);
        return forces.Options.TargetOrder switch
        {
            TargetOrder.Fixed => targets.OrderBy(x => x.Kind).ThenBy(Distance),
            TargetOrder.Matter => targets
                .Select(x => (Target: x, Value: Value(forces, NearestArmy(free, x.Hexagon), x)))
                .Where(x => x.Value >= 0)
                .OrderByDescending(x => x.Value)
                .ThenBy(x => Distance(x.Target))
                .Select(x => x.Target),
            _ => throw new InvalidOperationException($"Unknown target order {forces.Options.TargetOrder}.")
        };
    }

    /// <summary>
    /// Every target there is, in the order of their kinds; a hexagon counts once, as its first kind.
    /// </summary>
    private static IEnumerable<Target> Candidates(Forces forces, Dictionary<Hexagon, Army> free, Scout? scout)
    {
        Situation situation = forces.Situation;
        Knowledge knowledge = forces.Knowledge;
        IEnumerable<Hexagon> all = situation.Settings.HexagonSettings.Keys.Order();
        IEnumerable<Hexagon> own = situation.Player.Compounds.Keys
            .Union(situation.Player.Armies.Where(x => x.Value.Dot > 0).Select(x => x.Key))
            .Order();
        foreach (Hexagon hexagon in own.Where(x => forces.Opponents.Reaching(x).Values.Sum(y => y.Total) > 0 && !IsOnlyTheScout(situation, scout, x)))
        {
            yield return new Target(hexagon, TargetKind.Defense);
        }
        foreach (Hexagon hexagon in all.Where(x => situation.View.Observations.GetValueOrDefault(x)?.OpponentUnitCounts.Any(y => y.Key != Neutral.Id && y.Value > 0) == true))
        {
            yield return new Target(hexagon, TargetKind.EnemyArmy);
        }
        foreach (Hexagon hexagon in all.Where(x => !forces.Opponents.NeutralArmy(x).IsEmpty && Economy.IsWorthAPlane(knowledge, x) && knowledge.OpponentBuildings(x).IsEmpty))
        {
            yield return new Target(hexagon, TargetKind.Guard);
        }
        List<Hexagon> buildings = [.. OpponentHexagons(knowledge)];
        foreach (Hexagon hexagon in buildings)
        {
            yield return new Target(hexagon, TargetKind.Buildings);
        }
        if (buildings.Count == 0 && Unexplored(situation, knowledge, free.Keys.Order().First()) is Hexagon unexplored)
        {
            yield return new Target(unexplored, TargetKind.Explore);
        }
    }

    /// <summary>
    /// The scout goes near the bases of opponents on purpose; it is not defended.
    /// </summary>
    private static bool IsOnlyTheScout(Situation situation, Scout? scout, Hexagon hexagon)
    {
        return scout?.Position == hexagon &&
            situation.Player.Compounds.GetValueOrDefault(hexagon).IsEmpty &&
            situation.Player.Armies.GetValueOrDefault(hexagon).Total <= 1;
    }

    /// <summary>
    /// The smallest part of the army that wins at the target and leaves the rest safe, or null.
    /// A larger part wins more surely and leaves a weaker rest, so the smallest part that wins is
    /// the only candidate besides the whole army, which leaves nothing behind.
    /// </summary>
    private static Army? Group(Forces forces, Hexagon source, Army army, Target target)
    {
        Opposition opposition = FightForecast.At(forces.Opponents, target.Hexagon);
        if (!Wins(forces, army, opposition, target))
        {
            return null;
        }
        int lower = 1;
        int upper = army.Total;
        while (lower < upper)
        {
            int units = (lower + upper) / 2;
            if (Wins(forces, FightForecast.Slice(army, units), opposition, target))
            {
                upper = units;
            }
            else
            {
                lower = units + 1;
            }
        }
        Army group = FightForecast.Slice(army, upper);
        return IsSafe(forces, army - group, FightForecast.At(forces.Opponents, source)) ? group : army;
    }

    private static bool Wins(Forces forces, Army group, Opposition opposition, Target target)
    {
        Army survivors = forces.Survivors(group, opposition);
        bool clearly = survivors.Total >= Math.Max(1, group.Total * forces.Options.AttackSurvivorShare);
        return target.Kind switch
        {
            TargetKind.Defense => survivors.Total > 0,
            TargetKind.Buildings => clearly && !Destruction.Of(forces.Situation.Settings, forces.Situation.Player.UpgradeLevels, survivors, forces.Knowledge.OpponentBuildings(target.Hexagon)).IsEmpty,
            _ => clearly
        };
    }

    /// <summary>
    /// The rest of an army is safe where it stands when nothing can reach it there or it wins.
    /// </summary>
    private static bool IsSafe(Forces forces, Army rest, Opposition opposition)
    {
        return rest.IsEmpty || opposition.IsEmpty || forces.Survivors(rest, opposition).Total > 0;
    }

    /// <summary>
    /// What a fight at the target is worth in matter, see <see cref="TargetOrder.Matter"/>.
    /// </summary>
    private static int Value(Forces forces, Army army, Target target)
    {
        Situation situation = forces.Situation;
        GameSettings settings = situation.Settings;
        Hexagon hexagon = target.Hexagon;
        Opposition opposition = FightForecast.At(forces.Opponents, hexagon);
        Army lost = Army.Empty;
        int fallen = 0;
        if (!opposition.IsEmpty)
        {
            ImmutableArray<WeightedFight> fights = FightForecast.Fights(situation, forces.Opponents, army, opposition);
            string player = situation.View.PlayerId;
            lost = UncertainFight.Mean(fights.Select(x => (x.Fight.Losses.GetValueOrDefault(player), x.Weight)));
            fallen = (int)Math.Round(fights.Sum(x => x.Weight * x.Fight.Losses.Where(y => y.Key != player).Sum(y => Costs.Training(settings, y.Value).Matter)) / fights.Sum(x => x.Weight));
        }
        Army survivors = army - lost;
        int gained = fallen + Costs.Construction(settings, Destruction.Of(settings, situation.Player.UpgradeLevels, survivors, forces.Knowledge.OpponentBuildings(hexagon))).Matter;
        if (!survivors.IsEmpty && target.Kind == TargetKind.Defense)
        {
            Army dots = Army.FromUnit(Unit.Dot, situation.Player.Armies.GetValueOrDefault(hexagon).Dot);
            gained += Costs.Construction(settings, situation.Player.Compounds.GetValueOrDefault(hexagon)).Matter + Costs.Training(settings, dots).Matter;
        }
        if (!survivors.IsEmpty && target.Kind == TargetKind.Guard)
        {
            Army harvesters = Harvest.Capacity(settings, hexagon);
            int harvest = Harvest.Of(settings, hexagon, harvesters, Compound.FromBuilding(Building.Plane, 1), Compound.Empty, forces.Knowledge.MatterLeft(hexagon)).Matter;
            gained += harvest * settings.ConstructionDuration.Plane;
        }
        return gained - Costs.Training(settings, lost).Matter;
    }

    private static Army NearestArmy(Dictionary<Hexagon, Army> free, Hexagon hexagon)
    {
        return free[free.Keys.Order().OrderBy(hexagon.DistanceTo).First()];
    }

    private static void Send(Forces forces, CommandsBuilder commands, Hexagon source, Hexagon target, Army group, double? share)
    {
        if (target != source && Step(forces, source, target, group, share) is Hexagon step)
        {
            commands.Move(source, step, group);
        }
    }

    /// <summary>
    /// The hexagon the whole group reaches this turn that lies nearest to the target, or null if
    /// none brings it closer. Where an opponent stands now says little, it can move; a hexagon on
    /// the way is passable when nothing can reach it at the end of the turn or the group keeps
    /// the share of its units there; without a share every hexagon is passable. Equal hexagons
    /// are rolled.
    /// </summary>
    private static Hexagon? Step(Forces forces, Hexagon origin, Hexagon target, Army group, double? share)
    {
        IEnumerable<Hexagon> steps = Movement.Destinations(forces.Situation.Settings, origin, group)
            .Where(x => x.Value == group && target.DistanceTo(x.Key) < target.DistanceTo(origin))
            .Select(x => x.Key)
            .Order()
            .Where(x => x == target || share is not double required || Passes(forces, group, x, required));
        return Situation.Nearest(steps, target, forces.Random);
    }

    private static bool Passes(Forces forces, Army group, Hexagon hexagon, double share)
    {
        Opposition opposition = FightForecast.At(forces.Opponents, hexagon);
        return opposition.IsEmpty || forces.Survivors(group, opposition).Total >= Math.Max(1, group.Total * share);
    }

    /// <summary>
    /// No income this turn and none to come (<see cref="Economy.CanEarnAgain"/>). Waiting gains
    /// nothing more, so everything attacks and fights its way through.
    /// </summary>
    private static bool IsFinale(Situation situation, Knowledge knowledge, OpponentModel opponents, CommandsBuilder commands, Scout? scout)
    {
        return situation.Income.IsEmpty && !Economy.CanEarnAgain(situation, knowledge, opponents, commands, scout);
    }

    private static void Finale(Forces forces, CommandsBuilder commands, PossibleOrders possible)
    {
        foreach (Hexagon hexagon in possible.PerHexagon.Keys.Order())
        {
            Army army = possible.On(hexagon).Movable;
            if (!army.IsEmpty &&
                (Nearest(OpponentHexagons(forces.Knowledge), hexagon) ?? Unexplored(forces.Situation, forces.Knowledge, hexagon)) is Hexagon target)
            {
                Send(forces, commands, hexagon, target, army, null);
            }
        }
    }

    private static IEnumerable<Hexagon> OpponentHexagons(Knowledge knowledge)
    {
        return knowledge.Settings.HexagonSettings.Keys.Order().Where(x => !knowledge.OpponentBuildings(x).IsEmpty);
    }

    /// <summary>
    /// The nearest hexagon seen longest ago, never seen counts as longest. That is where an
    /// opponent may have built without being seen.
    /// </summary>
    private static Hexagon? Unexplored(Situation situation, Knowledge knowledge, Hexagon origin)
    {
        return situation.Settings.HexagonSettings.Keys.Order()
            .Where(x => !(situation.View.Observations.GetValueOrDefault(x)?.Visibility >= FogOfWar.UnitObservationThreshold))
            .OrderBy(x => knowledge.LastSeen(x) is ushort turn ? turn : -1)
            .ThenBy(origin.DistanceTo)
            .Select(x => (Hexagon?)x)
            .FirstOrDefault();
    }

    /// <summary>
    /// The first of the nearest hexagons in their order.
    /// </summary>
    private static Hexagon? Nearest(IEnumerable<Hexagon> hexagons, Hexagon origin)
    {
        return hexagons.OrderBy(origin.DistanceTo).Select(x => (Hexagon?)x).FirstOrDefault();
    }

    /// <summary>
    /// What every step of the phase reads.
    /// </summary>
    private sealed record Forces(Situation Situation, Knowledge Knowledge, OpponentModel Opponents, RuleBotOptions Options, Random Random)
    {
        public Army Survivors(Army army, Opposition opposition)
        {
            return FightForecast.Survivors(Situation, Opponents, army, opposition);
        }
    }
}
