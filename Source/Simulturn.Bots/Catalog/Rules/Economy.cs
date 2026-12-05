using Simulturn.Core.Engine;
using Simulturn.Core.Model;
using Simulturn.Core.Model.Commands;

namespace Simulturn.Bots.Catalog.Rules;

/// <summary>
/// Works out what the <see cref="RuleBot"/> lacks, without giving an order. The needs come in the
/// order they are paid in: space first, because without it no unit is trained, then the plane of
/// a new hexagon, then the dots.
/// </summary>
internal static class Economy
{
    public static ImmutableArray<Need> Needs(Situation situation, CommandsBuilder commands, Pioneer? pioneer)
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
        foreach ((Hexagon hexagon, int count) in Dots(situation, commands, pioneer))
        {
            needs.Add(new DotNeed(hexagon, count));
        }
        return needs.ToImmutable();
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
    /// When all of them harvest and there is still a hexagon to claim, one more dot is trained to
    /// become the pioneer, unless a dot is spare already or a pioneer is on its way.
    /// </summary>
    private static IEnumerable<(Hexagon Hexagon, int Count)> Dots(Situation situation, CommandsBuilder commands, Pioneer? pioneer)
    {
        List<(Hexagon Hexagon, int Count)> dots = [];
        bool full = true;
        bool spare = false;
        foreach (Hexagon hexagon in Situation.Ordered(situation.Player.Compounds.Keys))
        {
            if (situation.Player.Compounds[hexagon].Plane <= 0)
            {
                continue;
            }
            int builders = situation.Constructions(hexagon, commands).Sum();
            int have = situation.Dots(hexagon, commands);
            int missing = situation.WorthwhileHarvesters(hexagon) + builders - have;
            full &= missing <= 0 && situation.WorthwhileHarvesters(hexagon) == situation.Capacity(hexagon);
            spare |= have > situation.Capacity(hexagon) + builders;
            if (missing > 0)
            {
                dots.Add((hexagon, missing));
            }
        }
        bool claimable = pioneer is null && !situation.PlaneSites(commands, pioneer).Any() && situation.FreeFields(commands).Any();
        if (dots.Count == 0 && full && !spare && claimable)
        {
            Hexagon origin = situation.Player.Compounds.GetValueOrDefault(situation.Home).Plane > 0
                ? situation.Home
                : Situation.Ordered(situation.Player.Compounds.Where(x => x.Value.Plane > 0).Select(x => x.Key)).FirstOrDefault();
            if (situation.Player.Compounds.GetValueOrDefault(origin).Plane > 0)
            {
                dots.Add((origin, 1));
            }
        }
        return dots;
    }
}
