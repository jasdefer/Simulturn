using Simulturn.Core.Engine;
using Simulturn.Core.Extensions;
using Simulturn.Core.Model;
using Simulturn.Core.Model.Commands;
using Simulturn.Core.Model.State;

namespace Simulturn.Bots.Catalog.Rules;

/// <summary>
/// Works out what the <see cref="RuleBot"/> lacks, without giving an order. The needs come in the
/// order they are paid in: space first, because without it no unit is trained, then the plane of
/// a new hexagon, then the dots, which pay for everything else, then the fighting units for the
/// free training buildings, the most valuable type first, and last another training building,
/// for a counter the bot cannot train yet or for what the buildings there cannot spend.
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
        if (Reserve(situation, commands) is int reserve and > 0)
        {
            needs.Add(new ReserveNeed(reserve));
        }
        foreach ((Hexagon hexagon, int count) in Dots(situation, commands))
        {
            needs.Add(new DotNeed(hexagon, count));
        }
        ImmutableArray<UnitValue> ranking = UnitChoice.Ranked(situation, commands, random);
        foreach ((Hexagon hexagon, Unit unit, int count) in Fighters(situation, commands, ranking))
        {
            needs.Add(new FighterNeed(hexagon, unit, count));
        }
        if (TrainingBuilding(situation, commands, ranking) is Building building)
        {
            needs.Add(new TrainingBuildingNeed(building));
        }
        return needs.ToImmutable();
    }

    /// <summary>
    /// The price of a plane and of a dot kept back once every own hexagon runs out before a plane
    /// elsewhere could be done: the walk of a dot to the nearest hexagon worth a plane plus the
    /// construction. The dot is kept too, because the dots may be lost by then. A hexagon without
    /// income lasts while it is worth a dot. Nothing is kept while a plane is built or ordered,
    /// when no hexagon is left to claim, or when without income the matter never reaches it.
    /// </summary>
    private static int Reserve(Situation situation, CommandsBuilder commands)
    {
        GameSettings settings = situation.Settings;
        PlayerState player = situation.Player;
        if (player.Constructions.Values.Any(x => x.Plane > 0) || commands.Commands.Values.Any(x => x.Construction.Plane > 0))
        {
            return 0;
        }
        List<Hexagon> claimable = [.. Situation.Ordered(settings.HexagonSettings.Keys)
            .Where(x => situation.IsWorthAPlane(x) && situation.Buildings(x, commands).IsEmpty && situation.KnownBuildings(x).IsEmpty)];
        if (claimable.Count == 0)
        {
            return 0;
        }
        foreach (Hexagon field in Situation.Ordered(player.Compounds.Keys).Where(x => player.Compounds[x].Plane > 0 && situation.KnownMatter(x) > 0))
        {
            int lead = claimable.Min(x => situation.WalkTurns(field, x)) + settings.ConstructionDuration.Plane;
            int lasts = situation.TurnsUntilEmpty(field) ?? (situation.WorthwhileHarvesters(field) > 0 ? int.MaxValue : 0);
            if (lasts > lead)
            {
                return 0;
            }
        }
        int reserve = Costs.Construction(settings, Building.Plane).Matter + Costs.Training(settings, Unit.Dot).Matter;
        return situation.Income.IsEmpty && player.Matter < reserve ? 0 : reserve;
    }

    /// <summary>
    /// The fighting units the free training buildings take, the most valuable type first
    /// (<see cref="UnitChoice"/>).
    /// </summary>
    private static IEnumerable<(Hexagon Hexagon, Unit Unit, int Count)> Fighters(Situation situation, CommandsBuilder commands, ImmutableArray<UnitValue> ranking)
    {
        foreach (Hexagon hexagon in Situation.Ordered(situation.Player.Compounds.Keys))
        {
            Army training = situation.Player.Trainings.On(hexagon) + commands.On(hexagon).Training;
            Army free = Occupancy.FreeTrainingSlots(situation.Player.Compounds[hexagon], training);
            foreach (UnitValue value in ranking.Where(x => free[x.Unit] > 0))
            {
                yield return (hexagon, value.Unit, free[value.Unit]);
            }
        }
    }

    /// <summary>
    /// One more training building, for the most valuable type: when that type has no training
    /// building and is worth more than every type the bot can train, so a counter is built even
    /// though the matter does not keep every building busy; or while the buildings there cannot
    /// spend what comes in, the income of a turn plus a share of the store.
    /// </summary>
    private static Building? TrainingBuilding(Situation situation, CommandsBuilder commands, ImmutableArray<UnitValue> ranking)
    {
        GameSettings settings = situation.Settings;
        Compound buildings = Situation.Ordered(situation.Player.Compounds.Keys.Union(situation.Player.Constructions.Keys.Select(x => x.Hexagon)))
            .Select(x => situation.Buildings(x, commands))
            .Sum();
        Army slots = Occupancy.TrainingSlots(buildings) with { Dot = 0 };
        UnitValue best = ranking[0];
        Building building = GameSettings.TrainingBuilding(best.Unit);
        List<UnitValue> trainable = [.. ranking.Where(x => slots[x.Unit] > 0)];
        if (slots[best.Unit] <= 0 && (trainable.Count == 0 || best.CompareTo(trainable.Max()) > 0))
        {
            return building;
        }
        double spentPerTurn = Enum.GetValues<Unit>()
            .Where(x => x != Unit.Dot)
            .Sum(x => (double)slots[x] * Costs.Training(settings, x).Matter / Math.Max(1, (int)settings.TrainingDuration[x]));
        double coming = situation.Income.Values.Sum(x => x.Matter) +
            (double)situation.Player.Matter / Math.Max(1, (int)settings.ConstructionDuration[building]);
        return coming > spentPerTurn ? building : null;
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
    /// A bot without any dot trains one to claim a free hexagon, on the plane nearest to it.
    /// </summary>
    private static IEnumerable<(Hexagon Hexagon, int Count)> Dots(Situation situation, CommandsBuilder commands)
    {
        PlayerState player = situation.Player;
        List<Hexagon> planes = [.. Situation.Ordered(player.Compounds.Keys).Where(x => player.Compounds[x].Plane > 0)];
        bool any = false;
        foreach (Hexagon hexagon in planes)
        {
            int missing = situation.MissingDots(hexagon, commands);
            if (missing > 0)
            {
                any = true;
                yield return (hexagon, missing);
            }
        }
        if (any ||
            planes.Count == 0 ||
            player.Armies.Values.Any(x => x.Dot > 0) ||
            player.Trainings.Values.Any(x => x.Dot > 0))
        {
            yield break;
        }
        List<Hexagon> fields = [.. situation.FreeFields(commands)];
        if (fields.Count > 0)
        {
            yield return (planes.MinBy(x => fields.Min(x.DistanceTo)), 1);
        }
    }
}
