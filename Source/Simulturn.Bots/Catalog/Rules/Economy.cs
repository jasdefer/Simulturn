using Simulturn.Core.Engine;
using Simulturn.Core.Extensions;
using Simulturn.Core.Model;
using Simulturn.Core.Model.Commands;

namespace Simulturn.Bots.Catalog.Rules;

/// <summary>
/// Works out what the <see cref="RuleBot"/> lacks, without giving an order. The needs come in the
/// order they are paid in: space first, because without it no unit is trained, then the plane of
/// a new hexagon, then the dots, which pay for everything else, then the fighting units for the
/// free training buildings, and last another training building for what they cannot spend.
/// </summary>
internal static class Economy
{
    public static ImmutableArray<Need> Needs(Situation situation, CommandsBuilder commands, Pioneer? pioneer, Random random)
    {
        var needs = ImmutableArray.CreateBuilder<Need>();
        int axes = Axes(situation, commands);
        if (axes > 0)
        {
            needs.Add(new SpaceNeed(axes));
        }
        foreach (Hexagon site in situation.PlaneSites(commands, pioneer))
        {
            needs.Add(new PlaneNeed(site));
        }
        foreach ((Hexagon hexagon, int count) in Dots(situation, commands))
        {
            needs.Add(new DotNeed(hexagon, count));
        }
        Army target = TargetMix();
        foreach ((Hexagon hexagon, Unit unit, int count) in Fighters(situation, commands, target, random))
        {
            needs.Add(new FighterNeed(hexagon, unit, count));
        }
        if (TrainingBuilding(situation, commands, target, random) is Building building)
        {
            needs.Add(new TrainingBuildingNeed(building));
        }
        return needs.ToImmutable();
    }

    /// <summary>
    /// The share of every fighting unit the army aims at. Without knowing the opponent every type
    /// is worth the same.
    /// </summary>
    private static Army TargetMix()
    {
        return Army.PerUnit(unit => unit == Unit.Dot ? 0 : 1);
    }

    /// <summary>
    /// The fighting units the free training buildings take, the type the army lacks most against
    /// its target mix first. Equal gaps are rolled.
    /// </summary>
    private static IEnumerable<(Hexagon Hexagon, Unit Unit, int Count)> Fighters(Situation situation, CommandsBuilder commands, Army target, Random random)
    {
        Army own = OwnFighters(situation, commands);
        List<Unit> order = ByGap(own, target, random);
        foreach (Hexagon hexagon in Situation.Ordered(situation.Player.Compounds.Keys))
        {
            Army training = situation.Player.Trainings.On(hexagon) + commands.On(hexagon).Training;
            Army free = Occupancy.FreeTrainingSlots(situation.Player.Compounds[hexagon], training);
            foreach (Unit unit in order.Where(x => free[x] > 0))
            {
                yield return (hexagon, unit, free[unit]);
            }
        }
    }

    /// <summary>
    /// One more training building while the ones there cannot spend what comes in: the income of
    /// a turn plus a share of the store is more than they train per turn. It is for the type the
    /// army lacks most in buildings against its target mix; equal gaps are rolled.
    /// </summary>
    private static Building? TrainingBuilding(Situation situation, CommandsBuilder commands, Army target, Random random)
    {
        GameSettings settings = situation.Settings;
        Compound buildings = Situation.Ordered(situation.Player.Compounds.Keys.Union(situation.Player.Constructions.Keys.Select(x => x.Hexagon)))
            .Select(x => situation.Buildings(x, commands))
            .Sum();
        Army slots = Occupancy.TrainingSlots(buildings) with { Dot = 0 };
        Unit unit = ByGap(slots, target, random)[0];
        Building building = GameSettings.TrainingBuilding(unit);
        double spentPerTurn = Enum.GetValues<Unit>()
            .Where(x => x != Unit.Dot)
            .Sum(x => (double)slots[x] * Costs.Training(settings, x).Matter / Math.Max(1, (int)settings.TrainingDuration[x]));
        double coming = situation.Income.Values.Sum(x => x.Matter) +
            (double)situation.Player.Matter / Math.Max(1, (int)settings.ConstructionDuration[building]);
        return coming > spentPerTurn ? building : null;
    }

    private static Army OwnFighters(Situation situation, CommandsBuilder commands)
    {
        Army own = situation.Player.Armies.Values.Sum() + situation.Player.Trainings.Values.Sum() +
            commands.Commands.Values.Select(x => x.Training).Sum();
        return own with { Dot = 0 };
    }

    /// <summary>
    /// The fighting units by how far the army falls short of the target mix, the farthest first.
    /// Units with the same gap are in a rolled order.
    /// </summary>
    private static List<Unit> ByGap(Army have, Army target, Random random)
    {
        List<Unit> units = [.. Enum.GetValues<Unit>().Where(x => target[x] > 0)];
        double total = Math.Max(1, units.Sum(x => (int)have[x]));
        double weights = units.Sum(x => (int)target[x]);
        return [.. units
            .Select(unit => (Unit: unit, Gap: target[unit] / weights - have[unit] / total, Roll: random.Next()))
            .OrderByDescending(x => x.Gap)
            .ThenBy(x => x.Roll)
            .Select(x => x.Unit)];
    }

    /// <summary>
    /// An axis ordered now gives its space after its construction. Until then the bot lives on the
    /// space it has and what its pending buildings give. If what is left then does not cover the
    /// consumption of one more turn, it needs axes now, as many as cover it.
    /// </summary>
    public static int Axes(Situation situation, CommandsBuilder commands)
    {
        GameSettings settings = situation.Settings;
        int duration = settings.ConstructionDuration.Axis;
        int axisSpace = Occupancy.ProvidedSpace(settings, Compound.FromBuilding(Building.Axis, 1));
        double consumption = Consumption(situation, commands, duration);
        if (axisSpace <= 0 || consumption <= 0)
        {
            return 0;
        }
        int free = Occupancy.FreeSpace(situation.View, commands.Commands, (ushort)(situation.View.Turn + duration));
        double left = free - consumption * duration;
        return left >= consumption ? 0 : (int)Math.Ceiling((consumption - left) / axisSpace);
    }

    /// <summary>
    /// The space the bot takes per turn: what its training buildings train per turn, dots only
    /// where harvesters are missing, at most what the income and a share of the matter in store pay.
    /// The store is spread over the turns until a new building helps.
    /// </summary>
    public static double Consumption(Situation situation, CommandsBuilder commands, int turns)
    {
        GameSettings settings = situation.Settings;
        double space = 0;
        double matter = 0;
        foreach (Hexagon hexagon in Situation.Ordered(situation.Player.Compounds.Keys))
        {
            Army slots = Occupancy.TrainingSlots(situation.Buildings(hexagon, commands));
            int missingDots = Math.Max(0, situation.WorthwhileHarvesters(hexagon) - situation.Dots(hexagon, commands));
            foreach (Unit unit in Enum.GetValues<Unit>())
            {
                double perTurn = (double)slots[unit] / Math.Max(1, (int)settings.TrainingDuration[unit]);
                if (unit == Unit.Dot)
                {
                    perTurn = Math.Min(perTurn, missingDots);
                }
                OrderCost price = Costs.Training(settings, unit);
                space += perTurn * price.Space;
                matter += perTurn * price.Matter;
            }
        }
        double affordable = situation.Income.Values.Sum(x => x.Matter) + (double)situation.Player.Matter / Math.Max(1, turns);
        return matter > affordable ? space * affordable / matter : space;
    }

    /// <summary>
    /// A hexagon with a plane gets the harvesters worth training there and one dot per construction.
    /// </summary>
    private static IEnumerable<(Hexagon Hexagon, int Count)> Dots(Situation situation, CommandsBuilder commands)
    {
        foreach (Hexagon hexagon in Situation.Ordered(situation.Player.Compounds.Keys))
        {
            int missing = situation.MissingDots(hexagon, commands);
            if (situation.Player.Compounds[hexagon].Plane > 0 && missing > 0)
            {
                yield return (hexagon, missing);
            }
        }
    }
}
