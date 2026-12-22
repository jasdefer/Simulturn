using Simulturn.Core.Assessment;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Extensions;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Bots.Catalog.Rules;

/// <summary>
/// What the <see cref="RuleBot"/> orders in a turn: the needs in the order they are paid in, and
/// the matter every need that may not touch it leaves (<see cref="Need.MayUseReserve"/>).
/// </summary>
internal sealed record Plan(ImmutableArray<Need> Needs, int Reserve);

/// <summary>
/// Works out what the <see cref="RuleBot"/> lacks, without giving an order, and holds its
/// heuristics of the economy: which hexagons are worth a plane and free to claim, how many dots a
/// hexagon wants, whether the bot can still earn. The needs come in the order they are paid in:
/// space first, because without it no unit is trained, then the plane of a new hexagon, then the
/// dots, which pay for everything else, then the fighting units for the free training buildings,
/// the most valuable type first, and last another training building, for a counter the bot cannot
/// train yet or for what the buildings there cannot spend.
/// </summary>
internal static class Economy
{
    public static Plan Needs(Situation situation, Knowledge knowledge, OpponentModel opponents, CommandsBuilder commands, Pioneer? pioneer, Scout? scout, Random random)
    {
        var needs = ImmutableArray.CreateBuilder<Need>();
        int axes = Axes(situation, knowledge, commands);
        if (axes > 0)
        {
            needs.Add(new SpaceNeed(axes));
        }
        foreach (Hexagon site in PlaneSites(situation, knowledge, commands, pioneer, scout))
        {
            needs.Add(new PlaneNeed(site));
        }
        foreach ((Hexagon hexagon, int count) in Dots(situation, knowledge, commands))
        {
            needs.Add(new DotNeed(hexagon, count));
        }
        ImmutableArray<UnitValue> ranking = UnitChoice.Ranked(situation, opponents, commands, random);
        foreach ((Hexagon hexagon, Unit unit, int count) in Fighters(situation, commands, ranking))
        {
            needs.Add(new FighterNeed(hexagon, unit, count));
        }
        if (TrainingBuilding(situation, commands, ranking) is Building building)
        {
            needs.Add(new TrainingBuildingNeed(building));
        }
        return new Plan(needs.ToImmutable(), Reserve(situation, knowledge, commands));
    }

    public static bool IsWorthAPlane(Knowledge knowledge, Hexagon hexagon)
    {
        GameSettings settings = knowledge.Settings;
        return settings.HexagonSettings.TryGetValue(hexagon, out HexagonSettings? hexagonSettings) &&
            hexagonSettings.IsBuildable &&
            knowledge.MatterLeft(hexagon) > Costs.Construction(settings, Building.Plane).Matter;
    }

    /// <summary>
    /// A hexagon still to claim: worth a plane, and no building of the player or, as far as it
    /// knows, of an opponent stands there. A neutral guard may still stand on it.
    /// </summary>
    public static bool IsToClaim(Situation situation, Knowledge knowledge, CommandsBuilder commands, Hexagon hexagon)
    {
        return IsWorthAPlane(knowledge, hexagon) &&
            situation.Buildings(hexagon, commands).IsEmpty &&
            knowledge.OpponentBuildings(hexagon).IsEmpty;
    }

    /// <summary>
    /// A hexagon to claim that a pioneer can go to: as far as the player knows no unit of anybody
    /// else stands there, and no own dot either. Own fighting units there guard it; an own dot
    /// there waits for a plane already (<see cref="PlaneSites"/>).
    /// </summary>
    public static bool IsFreeForAPioneer(Situation situation, Knowledge knowledge, CommandsBuilder commands, Hexagon hexagon)
    {
        return IsToClaim(situation, knowledge, commands, hexagon) &&
            situation.Player.Armies.GetValueOrDefault(hexagon).Dot <= 0 &&
            knowledge.OtherUnits(hexagon) == 0;
    }

    /// <summary>
    /// The hexagons free for a pioneer (<see cref="IsFreeForAPioneer"/>).
    /// </summary>
    public static IEnumerable<Hexagon> FreeFields(Situation situation, Knowledge knowledge, CommandsBuilder commands)
    {
        return situation.Settings.HexagonSettings.Keys.Order().Where(x => IsFreeForAPioneer(situation, knowledge, commands, x));
    }

    /// <summary>
    /// The hexagons on which a dot waits for a plane: a free dot stays there, the hexagon is worth
    /// a plane, no plane of the player stands or is built there and no opponent is known to live
    /// there. The pioneer only passing through does not wait, and the dot of the scout at its
    /// post is not free.
    /// </summary>
    public static IEnumerable<Hexagon> PlaneSites(Situation situation, Knowledge knowledge, CommandsBuilder commands, Pioneer? pioneer, Scout? scout)
    {
        foreach (Hexagon hexagon in situation.Player.Armies.Keys.Order())
        {
            if (pioneer is { } passing && passing.Target != hexagon && passing.Position == hexagon)
            {
                continue;
            }
            if (situation.Buildings(hexagon, commands).Plane <= 0 &&
                Occupancy.FreeDots(situation.Staying(hexagon, commands), situation.Constructions(hexagon, commands)) > (scout?.Holds(hexagon) == true ? 1 : 0) &&
                IsWorthAPlane(knowledge, hexagon) &&
                knowledge.OpponentBuildings(hexagon).IsEmpty)
            {
                yield return hexagon;
            }
        }
    }

    /// <summary>
    /// The harvesters worth training on the hexagon: as many as harvest there, but only while
    /// every one of them harvests at least its price before the hexagon runs out.
    /// </summary>
    public static int WorthwhileHarvesters(Knowledge knowledge, Hexagon hexagon)
    {
        int capacity = Harvest.Capacity(knowledge.Settings, hexagon).Dot;
        int price = Costs.Training(knowledge.Settings, Unit.Dot).Matter;
        return Math.Min(capacity, price > 0 ? knowledge.MatterLeft(hexagon) / price : capacity);
    }

    /// <summary>
    /// The dots the hexagon lacks: the harvesters worth training there and one per construction,
    /// minus the dots it will have.
    /// </summary>
    public static int MissingDots(Situation situation, Knowledge knowledge, CommandsBuilder commands, Hexagon hexagon)
    {
        return WorthwhileHarvesters(knowledge, hexagon) + situation.Constructions(hexagon, commands).Sum() - situation.Dots(hexagon, commands);
    }

    /// <summary>
    /// The dots the planes of the hexagon train per turn.
    /// </summary>
    public static double DotTrainingRate(Situation situation, Hexagon hexagon)
    {
        return (double)Occupancy.TrainingSlots(situation.Player.Compounds.GetValueOrDefault(hexagon)).Dot / Math.Max(1, (int)situation.Settings.TrainingDuration.Dot);
    }

    /// <summary>
    /// How many turns a dot walks from one hexagon to another.
    /// </summary>
    public static int WalkTurns(Situation situation, Hexagon origin, Hexagon target)
    {
        return Movement.Turns(situation.Settings, Army.FromUnit(Unit.Dot, 1), origin.DistanceTo(target)) ?? int.MaxValue;
    }

    /// <summary>
    /// Whether the bot can earn again: a plane is in construction, or the matter pays a dot for an
    /// own plane with harvest left, a plane for a dot waiting for one, or a plane on a hexagon to
    /// claim (and a dot, without one): one free for a pioneer, or one whose neutral guard the
    /// whole army beats.
    /// </summary>
    public static bool CanEarnAgain(Situation situation, Knowledge knowledge, OpponentModel opponents, CommandsBuilder commands, Scout? scout)
    {
        PlayerState player = situation.Player;
        if (player.Constructions.Values.Any(x => x.Plane > 0))
        {
            return true;
        }
        int dot = Costs.Training(situation.Settings, Unit.Dot).Matter;
        int plane = Costs.Construction(situation.Settings, Building.Plane).Matter;
        bool harvestLeft = player.Compounds.Keys.Any(x => player.Compounds[x].Plane > 0 && WorthwhileHarvesters(knowledge, x) > 0);
        if (harvestLeft && player.Matter >= dot)
        {
            return true;
        }
        if (PlaneSites(situation, knowledge, commands, null, scout).Any() && player.Matter >= plane)
        {
            return true;
        }
        bool hasDot = player.Armies.Values.Any(x => x.Dot > 0);
        if (player.Matter < plane + (hasDot ? 0 : dot))
        {
            return false;
        }
        return FreeFields(situation, knowledge, commands).Any() || GuardedFields(situation, knowledge, opponents, commands).Any();
    }

    /// <summary>
    /// The hexagons to claim on which a neutral guard stands that the whole army beats.
    /// </summary>
    private static IEnumerable<Hexagon> GuardedFields(Situation situation, Knowledge knowledge, OpponentModel opponents, CommandsBuilder commands)
    {
        Army army = situation.Player.Armies.Values.Sum();
        return situation.Settings.HexagonSettings.Keys.Order()
            .Where(x => !opponents.NeutralArmy(x).IsEmpty && IsToClaim(situation, knowledge, commands, x))
            .Where(x => FightForecast.Survivors(situation, opponents, army, FightForecast.At(opponents, x)).Total > 0);
    }

    /// <summary>
    /// The price of a plane and of a dot kept back once every own hexagon runs out before a plane
    /// elsewhere could be done: the walk of a dot to the nearest hexagon to claim plus the
    /// construction. The dot is kept too, because the dots may be lost by then. A hexagon without
    /// income lasts while it is worth a dot. Nothing is kept while a plane is built or ordered,
    /// when no hexagon is left to claim, or when without income the matter never reaches it.
    /// </summary>
    private static int Reserve(Situation situation, Knowledge knowledge, CommandsBuilder commands)
    {
        GameSettings settings = situation.Settings;
        PlayerState player = situation.Player;
        if (player.Constructions.Values.Any(x => x.Plane > 0) || commands.Commands.Values.Any(x => x.Construction.Plane > 0))
        {
            return 0;
        }
        List<Hexagon> claimable = [.. settings.HexagonSettings.Keys.Order().Where(x => IsToClaim(situation, knowledge, commands, x))];
        if (claimable.Count == 0)
        {
            return 0;
        }
        foreach (Hexagon field in player.Compounds.Keys.Order().Where(x => player.Compounds[x].Plane > 0 && knowledge.MatterLeft(x) > 0))
        {
            int lead = claimable.Min(x => WalkTurns(situation, field, x)) + settings.ConstructionDuration.Plane;
            int lasts = TurnsUntilEmpty(situation, knowledge, field) ?? (WorthwhileHarvesters(knowledge, field) > 0 ? int.MaxValue : 0);
            if (lasts > lead)
            {
                return 0;
            }
        }
        int reserve = Costs.Construction(settings, Building.Plane).Matter + Costs.Training(settings, Unit.Dot).Matter;
        return situation.Income.IsEmpty && player.Matter < reserve ? 0 : reserve;
    }

    /// <summary>
    /// How many turns the hexagon still yields at the income of this turn, or null without income.
    /// </summary>
    private static int? TurnsUntilEmpty(Situation situation, Knowledge knowledge, Hexagon hexagon)
    {
        int income = situation.Income.GetValueOrDefault(hexagon)?.Matter ?? 0;
        return income > 0 ? (knowledge.MatterLeft(hexagon) + income - 1) / income : null;
    }

    /// <summary>
    /// The fighting units the free training buildings take, the most valuable type first
    /// (<see cref="UnitChoice"/>).
    /// </summary>
    private static IEnumerable<(Hexagon Hexagon, Unit Unit, int Count)> Fighters(Situation situation, CommandsBuilder commands, ImmutableArray<UnitValue> ranking)
    {
        foreach (Hexagon hexagon in situation.Player.Compounds.Keys.Order())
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
        Army slots = Occupancy.TrainingSlots(situation.AllBuildings(commands)) with { Dot = 0 };
        UnitValue best = ranking[0];
        Building building = GameSettings.TrainingBuilding(best.Unit);
        List<UnitValue> trainable = [.. ranking.Where(x => slots[x.Unit] > 0)];
        if (slots[best.Unit] <= 0 && (trainable.Count == 0 || best.CompareTo(trainable.Max()) > 0))
        {
            return building;
        }
        double spentPerTurn = Combat.CounteringUnits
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
    private static int Axes(Situation situation, Knowledge knowledge, CommandsBuilder commands)
    {
        GameSettings settings = situation.Settings;
        int duration = settings.ConstructionDuration.Axis;
        int axisSpace = Occupancy.ProvidedSpace(settings, situation.Player.UpgradeLevels, Compound.FromBuilding(Building.Axis, 1));
        double consumption = Consumption(situation, knowledge, commands, duration);
        if (axisSpace <= 0 || consumption <= 0)
        {
            return 0;
        }
        PlayerState then = Outlook.At(situation.View, commands.Commands, (ushort)(situation.View.Turn + duration));
        int free = then.AvailableSpace - then.UsedSpace;
        double left = free - consumption * duration;
        return left >= consumption ? 0 : (int)Math.Ceiling((consumption - left) / axisSpace);
    }

    /// <summary>
    /// The space the bot takes per turn: what its training buildings train per turn, dots only
    /// where harvesters are missing, at most what the income and a share of the matter in store pay.
    /// The store is spread over the turns until a new building helps.
    /// </summary>
    private static double Consumption(Situation situation, Knowledge knowledge, CommandsBuilder commands, int turns)
    {
        GameSettings settings = situation.Settings;
        double space = 0;
        double matter = 0;
        foreach (Hexagon hexagon in situation.Player.Compounds.Keys.Order())
        {
            Army slots = Occupancy.TrainingSlots(situation.Buildings(hexagon, commands));
            int missingDots = Math.Max(0, WorthwhileHarvesters(knowledge, hexagon) - situation.Dots(hexagon, commands));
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
    private static IEnumerable<(Hexagon Hexagon, int Count)> Dots(Situation situation, Knowledge knowledge, CommandsBuilder commands)
    {
        PlayerState player = situation.Player;
        List<Hexagon> planes = [.. player.Compounds.Keys.Order().Where(x => player.Compounds[x].Plane > 0)];
        bool any = false;
        foreach (Hexagon hexagon in planes)
        {
            int missing = MissingDots(situation, knowledge, commands, hexagon);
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
        List<Hexagon> fields = [.. FreeFields(situation, knowledge, commands)];
        if (fields.Count > 0)
        {
            yield return (planes.MinBy(x => fields.Min(x.DistanceTo)), 1);
        }
    }
}
