using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;

namespace Simulturn.Bots.Catalog.Rules;

/// <summary>
/// Orders the needs one after the other. Before every order it asks the engine what is still
/// possible and orders the need, at most up to that limit. A need that may not touch the reserve
/// (<see cref="Need.MayUseReserve"/>) leaves it. When the matter does not pay a need the bot
/// saves for (<see cref="Need.IsSavedFor"/>), it orders nothing more this turn.
/// </summary>
internal static class Purchasing
{
    public static void Order(Situation situation, Plan plan, CommandsBuilder commands)
    {
        foreach (Need need in plan.Needs)
        {
            int reserve = need.MayUseReserve ? 0 : plan.Reserve;
            bool lacksMatter = need.Value switch
            {
                SpaceNeed space => OrderAxes(situation, commands, space.Axes, reserve),
                PlaneNeed plane => OrderPlane(situation, commands, plane.Hexagon, reserve),
                DotNeed dots => OrderUnits(situation, commands, dots.Hexagon, Unit.Dot, dots.Count, reserve),
                FighterNeed fighters => OrderUnits(situation, commands, fighters.Hexagon, fighters.Unit, fighters.Count, reserve),
                TrainingBuildingNeed training => OrderTrainingBuilding(situation, commands, training.Building, reserve),
                _ => throw new InvalidOperationException("The need holds no value.")
            };
            if (lacksMatter && need.IsSavedFor)
            {
                return;
            }
        }
    }

    /// <summary>
    /// Whether the matter did not pay an axis.
    /// </summary>
    private static bool OrderAxes(Situation situation, CommandsBuilder commands, int axes, int reserve)
    {
        for (int i = 0; i < axes; i++)
        {
            if (!OrderAtHome(situation, commands, Building.Axis))
            {
                return LacksMatter(situation, Orders.Possible(situation.View, commands.Commands), Building.Axis, reserve);
            }
        }
        return false;
    }

    /// <summary>
    /// Buildings stand at home, elsewhere among the own buildings only if no dot is free there.
    /// Whether one was ordered.
    /// </summary>
    private static bool OrderAtHome(Situation situation, CommandsBuilder commands, Building building)
    {
        PossibleOrders possible = Orders.Possible(situation.View, commands.Commands);
        Hexagon? site = possible.PerHexagon.Keys
            .Order()
            .Where(hexagon => hexagon == situation.Home || !situation.Player.Compounds.GetValueOrDefault(hexagon).IsEmpty)
            .OrderBy(hexagon => hexagon == situation.Home ? 0 : 1)
            .Where(hexagon => possible.On(hexagon).Construction[building] > 0)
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
    /// A training building is never saved for: what it would train can wait. Whether the matter
    /// did not pay it.
    /// </summary>
    private static bool OrderTrainingBuilding(Situation situation, CommandsBuilder commands, Building building, int reserve)
    {
        PossibleOrders possible = Orders.Possible(situation.View, commands.Commands);
        if (LacksMatter(situation, possible, building, reserve))
        {
            return true;
        }
        OrderAtHome(situation, commands, building);
        return false;
    }

    /// <summary>
    /// Whether the matter did not pay the plane.
    /// </summary>
    private static bool OrderPlane(Situation situation, CommandsBuilder commands, Hexagon hexagon, int reserve)
    {
        PossibleOrders possible = Orders.Possible(situation.View, commands.Commands);
        if (possible.On(hexagon).Construction.Plane <= 0)
        {
            return LacksMatter(situation, possible, Building.Plane, reserve);
        }
        commands.Construct(hexagon, Compound.FromBuilding(Building.Plane, 1));
        return false;
    }

    /// <summary>
    /// As many units of the type as wanted, the hexagon trains and the matter beyond the reserve
    /// pays. Whether the matter did not pay all of them.
    /// </summary>
    private static bool OrderUnits(Situation situation, CommandsBuilder commands, Hexagon hexagon, Unit unit, int wanted, int reserve)
    {
        PossibleOrders possible = Orders.Possible(situation.View, commands.Commands);
        int affordable = Affordable(situation, possible, unit, reserve);
        int count = Math.Min(wanted, Math.Min((int)possible.On(hexagon).Training[unit], affordable));
        if (count > 0)
        {
            commands.Train(hexagon, Army.FromUnit(unit, (short)count));
        }
        return affordable < wanted;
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

    private static bool LacksMatter(Situation situation, PossibleOrders possible, Building building, int reserve)
    {
        return possible.Budget.Matter - reserve < Costs.Construction(situation.Settings, building).Matter;
    }
}
