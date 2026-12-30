using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;

namespace Simulturn.Web.Client.Sheets;

/// <summary>
/// How many units of a <see cref="FieldOwner"/> harvest on a field and how many can at most, so
/// nobody trains dots there that bring nothing. Both numbers come from the engine.
/// </summary>
/// <param name="Harvesters">
/// The units that harvest in the turn with the orders of the owner: one that builds is missing, one
/// that leaves still harvests. After the last turn of a game it is who could.
/// </param>
/// <param name="Capacity">The most that harvest there at the same time.</param>
public sealed record FieldHarvest(int Harvesters, int Capacity)
{
    /// <summary>
    /// The harvest of an owner whose units are known, or null where it has no plane or no matter is left.
    /// </summary>
    internal static FieldHarvest? Of(GameSettings settings, Hexagon hexagon, FieldOwner owner, int matter)
    {
        return owner.Buildings.Plane == 0 || matter == 0
            ? null
            : new FieldHarvest(
                Harvest.Of(settings, hexagon, owner.Units, owner.Buildings, owner.BuildingsOrdered, matter).Harvesters.Total,
                Harvest.Capacity(settings, hexagon).Total);
    }
}
