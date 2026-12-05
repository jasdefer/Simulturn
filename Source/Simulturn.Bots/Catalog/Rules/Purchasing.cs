using Simulturn.Core.Engine;
using Simulturn.Core.Model;
using Simulturn.Core.Model.Commands;

namespace Simulturn.Bots.Catalog.Rules;

/// <summary>
/// Orders the needs one after the other. Before every order it asks the engine what is still
/// possible and orders the need, at most up to that limit. When the matter does not pay an axis
/// or a plane, the bot saves for it: it orders nothing more this turn.
/// </summary>
internal static class Purchasing
{
    private static readonly PossibleHexagonOrders _noOrders = new(Army.Empty, Compound.Empty, [], Army.Empty);

    public static void Order(Situation situation, ImmutableArray<Need> needs, CommandsBuilder commands)
    {
        foreach (Need need in needs)
        {
            bool goesOn = need.Value switch
            {
                SpaceNeed space => OrderAxes(situation, commands, space.Axes),
                PlaneNeed plane => OrderPlane(situation, commands, plane.Hexagon),
                DotNeed dots => OrderDots(situation, commands, dots),
                _ => throw new InvalidOperationException("The need holds no value.")
            };
            if (!goesOn)
            {
                return;
            }
        }
    }

    /// <summary>
    /// The axes stand at home, elsewhere only if no dot is free there.
    /// </summary>
    private static bool OrderAxes(Situation situation, CommandsBuilder commands, int axes)
    {
        for (int i = 0; i < axes; i++)
        {
            PossibleOrders possible = Orders.Possible(situation.View, commands.Commands);
            Hexagon? site = Situation.Ordered(possible.Hexagons.Keys)
                .Where(hexagon => hexagon == situation.Home || !situation.Player.Compounds.GetValueOrDefault(hexagon).IsEmpty)
                .OrderBy(hexagon => hexagon == situation.Home ? 0 : 1)
                .Where(hexagon => possible.Hexagons[hexagon].Construction.Axis > 0)
                .Select(hexagon => (Hexagon?)hexagon)
                .FirstOrDefault();
            if (site is not Hexagon hexagon)
            {
                return !LacksMatter(situation, possible, Building.Axis);
            }
            commands.Construct(hexagon, Compound.FromBuilding(Building.Axis, 1));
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

    private static bool OrderDots(Situation situation, CommandsBuilder commands, DotNeed need)
    {
        PossibleOrders possible = Orders.Possible(situation.View, commands.Commands);
        int count = Math.Min(need.Count, (int)Limit(possible, need.Hexagon).Training.Dot);
        if (count > 0)
        {
            commands.Train(need.Hexagon, Army.FromUnit(Unit.Dot, (short)count));
        }
        return true;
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
