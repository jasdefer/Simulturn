using Simulturn.Core.Engine;
using Simulturn.Core.Model;
using Simulturn.Core.Model.Commands;

namespace Simulturn.Bots.Catalog.Rules;

/// <summary>
/// Orders the needs one after the other. Before every order it asks the engine what is still
/// possible and orders the need, at most up to that limit. When the matter does not pay an axis
/// or a plane, the bot saves for it: it orders nothing more this turn. A reserve for the next
/// plane (<see cref="ReserveNeed"/>) is left by every order after it.
/// </summary>
internal static class Purchasing
{
    private static readonly PossibleHexagonOrders _noOrders = new(Army.Empty, Compound.Empty, [], Army.Empty);

    public static void Order(Situation situation, ImmutableArray<Need> needs, CommandsBuilder commands)
    {
        int reserve = 0;
        foreach (Need need in needs)
        {
            bool goesOn = need.Value switch
            {
                SpaceNeed space => OrderAxes(situation, commands, space.Axes),
                PlaneNeed plane => OrderPlane(situation, commands, plane.Hexagon),
                ReserveNeed kept => Keep(ref reserve, kept.Matter),
                DotNeed dots => OrderDots(situation, commands, dots, reserve),
                FighterNeed fighters => OrderFighters(situation, commands, fighters, reserve),
                TrainingBuildingNeed training => OrderTrainingBuilding(situation, commands, training.Building, reserve),
                _ => throw new InvalidOperationException("The need holds no value.")
            };
            if (!goesOn)
            {
                return;
            }
        }
    }

    /// <summary>
    /// When the matter does not pay an axis, the bot saves for it.
    /// </summary>
    private static bool OrderAxes(Situation situation, CommandsBuilder commands, int axes)
    {
        for (int i = 0; i < axes; i++)
        {
            if (!OrderAtHome(situation, commands, Building.Axis))
            {
                return !LacksMatter(situation, Orders.Possible(situation.View, commands.Commands), Building.Axis);
            }
        }
        return true;
    }

    /// <summary>
    /// Buildings stand at home, elsewhere among the own buildings only if no dot is free there.
    /// Whether one was ordered.
    /// </summary>
    private static bool OrderAtHome(Situation situation, CommandsBuilder commands, Building building)
    {
        PossibleOrders possible = Orders.Possible(situation.View, commands.Commands);
        Hexagon? site = Situation.Ordered(possible.Hexagons.Keys)
            .Where(hexagon => hexagon == situation.Home || !situation.Player.Compounds.GetValueOrDefault(hexagon).IsEmpty)
            .OrderBy(hexagon => hexagon == situation.Home ? 0 : 1)
            .Where(hexagon => possible.Hexagons[hexagon].Construction[building] > 0)
            .Select(hexagon => (Hexagon?)hexagon)
            .FirstOrDefault();
        if (site is not Hexagon hexagon)
        {
            return false;
        }
        commands.Construct(hexagon, Compound.FromBuilding(building, 1));
        return true;
    }

    /// <summary>
    /// The orders after it leave the matter for the next plane.
    /// </summary>
    private static bool Keep(ref int reserve, int matter)
    {
        reserve = matter;
        return true;
    }

    /// <summary>
    /// A training building is never saved for: what it would train can wait.
    /// </summary>
    private static bool OrderTrainingBuilding(Situation situation, CommandsBuilder commands, Building building, int reserve)
    {
        PossibleOrders possible = Orders.Possible(situation.View, commands.Commands);
        if (possible.Budget.Matter - reserve >= Costs.Construction(situation.Settings, building).Matter)
        {
            OrderAtHome(situation, commands, building);
        }
        return true;
    }

    private static bool OrderFighters(Situation situation, CommandsBuilder commands, FighterNeed need, int reserve)
    {
        PossibleOrders possible = Orders.Possible(situation.View, commands.Commands);
        int count = Math.Min(need.Count, Math.Min((int)Limit(possible, need.Hexagon).Training[need.Unit], Affordable(situation, possible, need.Unit, reserve)));
        if (count > 0)
        {
            commands.Train(need.Hexagon, Army.FromUnit(need.Unit, (short)count));
        }
        return true;
    }

    private static bool OrderPlane(Situation situation, CommandsBuilder commands, Hexagon hexagon)
    {
        PossibleOrders possible = Orders.Possible(situation.View, commands.Commands);
        if (Limit(possible, hexagon).Construction.Plane <= 0)
        {
            return !LacksMatter(situation, possible, Building.Plane);
        }
        commands.Construct(hexagon, Compound.FromBuilding(Building.Plane, 1));
        return true;
    }

    private static bool OrderDots(Situation situation, CommandsBuilder commands, DotNeed need, int reserve)
    {
        PossibleOrders possible = Orders.Possible(situation.View, commands.Commands);
        int count = Math.Min(need.Count, Math.Min((int)Limit(possible, need.Hexagon).Training.Dot, Affordable(situation, possible, Unit.Dot, reserve)));
        if (count > 0)
        {
            commands.Train(need.Hexagon, Army.FromUnit(Unit.Dot, (short)count));
        }
        return true;
    }

    /// <summary>
    /// How many units of the type the budget pays beyond the reserve.
    /// </summary>
    private static int Affordable(Situation situation, PossibleOrders possible, Unit unit, int reserve)
    {
        int price = Costs.Training(situation.Settings, unit).Matter;
        int left = Math.Max(0, possible.Budget.Matter - reserve);
        return price > 0 ? left / price : int.MaxValue;
    }

    private static bool LacksMatter(Situation situation, PossibleOrders possible, Building building)
    {
        return possible.Budget.Matter < Costs.Construction(situation.Settings, building).Matter;
    }

    private static PossibleHexagonOrders Limit(PossibleOrders possible, Hexagon hexagon)
    {
        return possible.Hexagons.GetValueOrDefault(hexagon) ?? _noOrders;
    }
}
