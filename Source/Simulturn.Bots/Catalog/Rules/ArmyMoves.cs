using Simulturn.Core.Engine;
using Simulturn.Core.Model;
using Simulturn.Core.Model.Commands;
using Simulturn.Core.Model.Report;
using Simulturn.Core.Model.State;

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
    public static void Move(Situation situation, CommandsBuilder commands, RuleBotOptions options, Random random)
    {
        PossibleOrders possible = Orders.Possible(situation.View, commands.Commands);
        if (IsFinale(situation, commands))
        {
            Finale(situation, commands, possible, random);
            return;
        }

        Dictionary<Hexagon, Army> free = [];
        foreach (Hexagon hexagon in Situation.Ordered(possible.Hexagons.Keys))
        {
            Army army = possible.Hexagons[hexagon].Movable with { Dot = 0 };
            if (!army.IsEmpty)
            {
                free.Add(hexagon, army);
            }
        }
        if (free.Count == 0)
        {
            return;
        }

        foreach (Target target in Targets(situation, free, options))
        {
            foreach (Hexagon source in Situation.Ordered(free.Keys).OrderBy(target.Hexagon.DistanceTo).ToList())
            {
                if (Group(situation, source, free[source], target, options) is not Army group)
                {
                    continue;
                }
                Send(situation, commands, source, target.Hexagon, group, target.Kind == TargetKind.Defense ? 0 : options.AttackSurvivorShare, random);
                free[source] -= group;
                if (free[source].IsEmpty)
                {
                    free.Remove(source);
                }
                break;
            }
        }

        Hexagon position = situation.Position();
        foreach (Hexagon source in Situation.Ordered(free.Keys))
        {
            Send(situation, commands, source, position, free[source], options.AttackSurvivorShare, random);
        }
    }

    private static IEnumerable<Target> Targets(Situation situation, Dictionary<Hexagon, Army> free, RuleBotOptions options)
    {
        List<Target> targets = [.. Candidates(situation, free).DistinctBy(x => x.Hexagon)];
        int Distance(Target target) => free.Keys.Min(target.Hexagon.DistanceTo);
        return options.TargetOrder switch
        {
            TargetOrder.Fixed => targets.OrderBy(x => x.Kind).ThenBy(Distance),
            TargetOrder.Matter => targets
                .Select(x => (Target: x, Value: Value(situation, NearestArmy(free, x.Hexagon), x)))
                .Where(x => x.Value >= 0)
                .OrderByDescending(x => x.Value)
                .ThenBy(x => Distance(x.Target))
                .Select(x => x.Target),
            _ => throw new ArgumentOutOfRangeException(nameof(options), options.TargetOrder, "Unknown target order.")
        };
    }

    /// <summary>
    /// Every target there is, in the order of their kinds; a hexagon counts once, as its first kind.
    /// </summary>
    private static IEnumerable<Target> Candidates(Situation situation, Dictionary<Hexagon, Army> free)
    {
        IEnumerable<Hexagon> all = Situation.Ordered(situation.Settings.HexagonSettings.Keys);
        IEnumerable<Hexagon> own = Situation.Ordered(situation.Player.Compounds.Keys
            .Union(situation.Player.Armies.Where(x => x.Value.Dot > 0).Select(x => x.Key)));
        foreach (Hexagon hexagon in own.Where(x => situation.OpponentsReaching(x).Total > 0 && !IsOnlyTheScout(situation, x)))
        {
            yield return new Target(hexagon, TargetKind.Defense);
        }
        foreach (Hexagon hexagon in all.Where(x => situation.View.Observations.GetValueOrDefault(x)?.OpponentUnitCounts.Any(y => y.Key != Neutral.Id && y.Value > 0) == true))
        {
            yield return new Target(hexagon, TargetKind.EnemyArmy);
        }
        foreach (Hexagon hexagon in all.Where(x => !situation.NeutralArmy(x).IsEmpty && situation.IsWorthAPlane(x) && situation.KnownBuildings(x).IsEmpty))
        {
            yield return new Target(hexagon, TargetKind.Guard);
        }
        List<Hexagon> buildings = [.. OpponentHexagons(situation)];
        foreach (Hexagon hexagon in buildings)
        {
            yield return new Target(hexagon, TargetKind.Buildings);
        }
        if (buildings.Count == 0 && Unexplored(situation, Situation.Ordered(free.Keys).First()) is Hexagon unexplored)
        {
            yield return new Target(unexplored, TargetKind.Explore);
        }
    }

    /// <summary>
    /// The scout goes near the bases of opponents on purpose; it is not defended.
    /// </summary>
    private static bool IsOnlyTheScout(Situation situation, Hexagon hexagon)
    {
        return situation.Scout?.Position == hexagon &&
            situation.Player.Compounds.GetValueOrDefault(hexagon).IsEmpty &&
            situation.Player.Armies.GetValueOrDefault(hexagon).Total <= 1;
    }

    /// <summary>
    /// The smallest part of the army that wins at the target and leaves the rest safe, or null.
    /// A larger part wins more surely and leaves a weaker rest, so the smallest part that wins is
    /// the only candidate besides the whole army, which leaves nothing behind.
    /// </summary>
    private static Army? Group(Situation situation, Hexagon source, Army army, Target target, RuleBotOptions options)
    {
        Opposition opposition = FightForecast.At(situation, target.Hexagon);
        if (!Wins(situation, army, opposition, target, options))
        {
            return null;
        }
        int lower = 1;
        int upper = army.Total;
        while (lower < upper)
        {
            int units = (lower + upper) / 2;
            if (Wins(situation, FightForecast.Slice(army, units), opposition, target, options))
            {
                upper = units;
            }
            else
            {
                lower = units + 1;
            }
        }
        Army group = FightForecast.Slice(army, upper);
        return IsSafe(situation, army - group, FightForecast.At(situation, source)) ? group : army;
    }

    private static bool Wins(Situation situation, Army group, Opposition opposition, Target target, RuleBotOptions options)
    {
        Army survivors = FightForecast.Survivors(situation, group, opposition);
        bool clearly = survivors.Total >= Math.Max(1, group.Total * options.AttackSurvivorShare);
        return target.Kind switch
        {
            TargetKind.Defense => survivors.Total > 0,
            TargetKind.Buildings => clearly && !Destruction.Of(situation.Settings, survivors, situation.KnownBuildings(target.Hexagon)).IsEmpty,
            _ => clearly
        };
    }

    /// <summary>
    /// The rest of an army is safe where it stands when nothing can reach it there or it wins.
    /// </summary>
    private static bool IsSafe(Situation situation, Army rest, Opposition opposition)
    {
        return rest.IsEmpty || opposition.IsEmpty || FightForecast.Survivors(situation, rest, opposition).Total > 0;
    }

    /// <summary>
    /// What a fight at the target is worth in matter, see <see cref="TargetOrder.Matter"/>.
    /// </summary>
    private static int Value(Situation situation, Army army, Target target)
    {
        GameSettings settings = situation.Settings;
        Hexagon hexagon = target.Hexagon;
        Opposition opposition = FightForecast.At(situation, hexagon);
        Army lost = Army.Empty;
        int fallen = 0;
        if (!opposition.IsEmpty)
        {
            List<(FightReport Fight, double Weight)> fights = [.. FightForecast.Fights(situation, army, opposition)];
            string player = situation.View.PlayerId;
            lost = FightForecast.Expected(fights.Select(x => (x.Fight.Losses[player], x.Weight)));
            fallen = (int)Math.Round(fights.Sum(x => x.Weight * x.Fight.Losses.Where(y => y.Key != player).Sum(y => Costs.Training(settings, y.Value).Matter)) / fights.Sum(x => x.Weight));
        }
        Army survivors = army - lost;
        int gained = fallen + Costs.Construction(settings, Destruction.Of(settings, survivors, situation.KnownBuildings(hexagon))).Matter;
        if (!survivors.IsEmpty && target.Kind == TargetKind.Defense)
        {
            Army dots = Army.FromUnit(Unit.Dot, situation.Player.Armies.GetValueOrDefault(hexagon).Dot);
            gained += Costs.Construction(settings, situation.Player.Compounds.GetValueOrDefault(hexagon)).Matter + Costs.Training(settings, dots).Matter;
        }
        if (!survivors.IsEmpty && target.Kind == TargetKind.Guard)
        {
            Army harvesters = Harvest.Capacity(settings, hexagon);
            int harvest = Harvest.Of(settings, hexagon, harvesters, Compound.FromBuilding(Building.Plane, 1), Compound.Empty, situation.KnownMatter(hexagon)).Matter;
            gained += harvest * settings.ConstructionDuration.Plane;
        }
        return gained - Costs.Training(settings, lost).Matter;
    }

    private static Army NearestArmy(Dictionary<Hexagon, Army> free, Hexagon hexagon)
    {
        return free[Situation.Ordered(free.Keys).OrderBy(hexagon.DistanceTo).First()];
    }

    private static void Send(Situation situation, CommandsBuilder commands, Hexagon source, Hexagon target, Army group, double? share, Random random)
    {
        if (target != source && Step(situation, source, target, group, share, random) is Hexagon step)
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
    private static Hexagon? Step(Situation situation, Hexagon origin, Hexagon target, Army group, double? share, Random random)
    {
        List<Hexagon> steps = [.. Situation.Ordered(Movement.Destinations(situation.Settings, origin, group)
                .Where(x => x.Value == group && target.DistanceTo(x.Key) < target.DistanceTo(origin))
                .Select(x => x.Key))
            .Where(x => x == target || share is not double required || Passes(situation, group, x, required))];
        if (steps.Count == 0)
        {
            return null;
        }
        int distance = steps.Min(target.DistanceTo);
        List<Hexagon> nearest = [.. steps.Where(x => target.DistanceTo(x) == distance)];
        return nearest[random.Next(nearest.Count)];
    }

    private static bool Passes(Situation situation, Army group, Hexagon hexagon, double share)
    {
        Opposition opposition = FightForecast.At(situation, hexagon);
        return opposition.IsEmpty || FightForecast.Survivors(situation, group, opposition).Total >= Math.Max(1, group.Total * share);
    }

    /// <summary>
    /// No income this turn and none to come: no plane in construction, no harvest left on an own
    /// plane that is worth a dot and that the matter pays one for, no dot waiting for a plane the
    /// matter pays, no free field that it pays a plane for (and a dot, without one). Waiting gains
    /// nothing more, so everything attacks and fights its way through.
    /// </summary>
    private static bool IsFinale(Situation situation, CommandsBuilder commands)
    {
        return situation.Income.IsEmpty && !CanEarnAgain(situation, commands);
    }

    private static bool CanEarnAgain(Situation situation, CommandsBuilder commands)
    {
        PlayerState player = situation.Player;
        if (player.Constructions.Values.Any(x => x.Plane > 0))
        {
            return true;
        }
        int dot = Costs.Training(situation.Settings, Unit.Dot).Matter;
        int plane = Costs.Construction(situation.Settings, Building.Plane).Matter;
        bool harvestLeft = player.Compounds.Keys.Any(x => player.Compounds[x].Plane > 0 && situation.WorthwhileHarvesters(x) > 0);
        if (harvestLeft && player.Matter >= dot)
        {
            return true;
        }
        if (situation.PlaneSites(commands, null).Any() && player.Matter >= plane)
        {
            return true;
        }
        bool hasDot = player.Armies.Values.Any(x => x.Dot > 0);
        return situation.FreeFields(commands).Any() && player.Matter >= plane + (hasDot ? 0 : dot);
    }

    private static void Finale(Situation situation, CommandsBuilder commands, PossibleOrders possible, Random random)
    {
        foreach (Hexagon hexagon in Situation.Ordered(possible.Hexagons.Keys))
        {
            Army army = possible.Hexagons[hexagon].Movable;
            if (!army.IsEmpty &&
                (Nearest(OpponentHexagons(situation), hexagon) ?? Unexplored(situation, hexagon)) is Hexagon target)
            {
                Send(situation, commands, hexagon, target, army, null, random);
            }
        }
    }

    private static IEnumerable<Hexagon> OpponentHexagons(Situation situation)
    {
        return Situation.Ordered(situation.Settings.HexagonSettings.Keys).Where(x => !situation.KnownBuildings(x).IsEmpty);
    }

    /// <summary>
    /// The nearest hexagon seen longest ago, never seen counts as longest. That is where an
    /// opponent may have built without being seen.
    /// </summary>
    private static Hexagon? Unexplored(Situation situation, Hexagon origin)
    {
        return Situation.Ordered(situation.Settings.HexagonSettings.Keys)
            .Where(x => situation.View.Observations.GetValueOrDefault(x)?.Visibility is not (Visibility.Visible or Visibility.Occupied))
            .OrderBy(x => situation.LastSeen(x) ?? -1)
            .ThenBy(origin.DistanceTo)
            .Select(x => (Hexagon?)x)
            .FirstOrDefault();
    }

    private static Hexagon? Nearest(IEnumerable<Hexagon> hexagons, Hexagon origin)
    {
        return hexagons.OrderBy(origin.DistanceTo).Select(x => (Hexagon?)x).FirstOrDefault();
    }
}
