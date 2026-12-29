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
public readonly record struct FieldArrow(FieldWay Way, int Count, Pen Pen)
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
               select new FieldArrow(new FieldWay(field.Hexagon, movement.Destination), movement.Army.Total, players[owner.PlayerId].Pen)
        ];
    }

    /// <summary>
    /// Whether one of the arrows is the same order. The pen does not matter: it only says how the
    /// arrow is looked at.
    /// </summary>
    public bool IsAmong(IEnumerable<FieldArrow> arrows)
    {
        (FieldWay way, int count) = (Way, Count);
        return arrows.Any(arrow => arrow.Way == way && arrow.Count == count);
    }
}

/// <summary>
/// A tip on the edge of the chosen field that sends its units to a neighbor.
/// </summary>
/// <param name="Way">From the chosen field to the neighbor.</param>
/// <param name="Key">The letter of the key that does the same.</param>
public readonly record struct MapTip(FieldWay Way, char Key);
