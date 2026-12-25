using Simulturn.Core.Rules.Model;

namespace Simulturn.Core.Rules.Engine;

/// <summary>
/// The movement rule: how far every unit type gets in one turn. The distance is the hexagon distance
/// between origin and destination; what lies in between plays no role, so an army passes other armies
/// and gaps in the map. <see cref="CommandValidator"/> and a client that offers destinations both ask here.
/// </summary>
public static class Movement
{
    /// <summary>
    /// The number of hexagons every unit type moves per turn.
    /// </summary>
    public static Army Range(GameSettings settings)
    {
        return settings.MovementRange;
    }

    /// <summary>
    /// The part of the army whose unit types get as far as the distance. This is the only place
    /// that compares a range with a distance.
    /// </summary>
    public static Army ReachableArmy(GameSettings settings, Army army, int distance)
    {
        Army range = Range(settings);
        Army reachable = army;
        foreach (Unit unit in EnumValues.Units)
        {
            if (range[unit] < distance)
            {
                reachable = reachable.AddUnit(unit, (short)-army[unit]);
            }
        }
        return reachable;
    }

    /// <summary>
    /// Whether a unit whose type is unknown may get as far as the distance in one turn: whether
    /// any type does. The sight of an opponent shows the number of its units, not their types.
    /// </summary>
    public static bool MayReach(GameSettings settings, int distance)
    {
        return !ReachableArmy(settings, new Army() { Triangle = 1, Circle = 1, Square = 1, Dot = 1 }, distance).IsEmpty;
    }

    /// <summary>
    /// The number of turns the whole army takes for the distance, every turn as far as its slowest
    /// type gets; 0 for no distance. Null when a type of the army never moves.
    /// </summary>
    public static int? Turns(GameSettings settings, Army army, int distance)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(distance);
        for (int turns = 1; turns <= distance; turns++)
        {
            int step = (distance + turns - 1) / turns;
            if (ReachableArmy(settings, army, step) == army)
            {
                return turns;
            }
        }
        return distance == 0 || army.IsEmpty ? 0 : null;
    }

    /// <summary>
    /// Every hexagon of the map that at least one unit of the army reaches from the origin, with the
    /// part of the army that gets there. The whole army reaches a hexagon when the part equals the army.
    /// The origin itself is no destination.
    /// </summary>
    public static ImmutableDictionary<Hexagon, Army> Destinations(GameSettings settings, Hexagon origin, Army army)
    {
        var destinations = ImmutableDictionary.CreateBuilder<Hexagon, Army>();
        foreach (Hexagon hexagon in settings.HexagonSettings.Keys)
        {
            if (hexagon == origin)
            {
                continue;
            }
            Army reachable = ReachableArmy(settings, army, origin.DistanceTo(hexagon));
            if (!reachable.IsEmpty)
            {
                destinations.Add(hexagon, reachable);
            }
        }
        return destinations.ToImmutable();
    }
}
