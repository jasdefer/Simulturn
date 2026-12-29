using System.Collections.Immutable;
using Simulturn.Core.Rules.Model;
using Simulturn.Web.Client.Sheets;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.Map;

/// <summary>
/// Units ordered to go from one field to another. An arrow lies over every view and means the same in
/// all of them, so it belongs to no view and to no channel of a field.
/// </summary>
/// <param name="Count">How many units go.</param>
public readonly record struct FieldArrow(Hexagon From, Hexagon To, int Count, Pen Pen)
{
    /// <summary>
    /// The arrows of everybody whose orders are known, one per field and destination.
    /// </summary>
    public static ImmutableArray<FieldArrow> All(IEnumerable<KnownField> fields, IReadOnlyDictionary<string, PlayerLabel> players)
    {
        return
        [
            .. from field in fields
               from owner in field.Owners
               from movement in owner.Orders.Movements
               select new FieldArrow(field.Hexagon, movement.Destination, movement.Army.Total, players[owner.PlayerId].Pen)
        ];
    }
}

/// <summary>
/// A tip on the edge of the chosen field that sends its units to a neighbor.
/// </summary>
/// <param name="Key">The letter of the key that does the same.</param>
public readonly record struct MapTip(Hexagon To, char Key);

/// <summary>
/// Something pulled from one field to another with the mouse.
/// </summary>
/// <param name="Only">The type that was pulled off the ring; without one it was pulled off the field, and it is up to the game who goes.</param>
public readonly record struct FieldPull(Hexagon From, Hexagon To, Unit? Only);
