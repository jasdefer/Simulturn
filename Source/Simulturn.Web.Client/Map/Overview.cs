using System.Globalization;
using Simulturn.Web.Client.Sheets;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.Map;

/// <summary>
/// The view Overview of the legend: the view Matter with the units on top. The center holds the
/// units of a field, else its matter, quiet and on the highlighter of matter. The ring is the mix of
/// the units with what is in training or ordered, where the types are known; the foot the matter your
/// own units stand on. The area is the colour of whoever stands there, the border of whoever built
/// there, dashed while nothing is finished and in pencil while the first building is an order. Units
/// ordered to leave are still counted, they stand there until the turn is over, but pale. Where
/// several players stand or build on one field, the field shows the one with the most; the others are
/// left to the detail of a field. The units an opponent started with are shown on the first sheet alone,
/// until they are seen: later the number would pass for a memory. Its slip still tells it.
/// </summary>
public static class Overview
{
    public static FieldChannels Of(KnownField field, IReadOnlyDictionary<string, PlayerLabel> players)
    {
        FieldNumber? center = null;
        FootNumber? foot = null;
        Pen? area = null;
        FieldOwner? army = SharedChannels.Most(field, owner => owner.UnitsAreFromTheStart ? 0 : owner.UnitCount);
        if (army is not null)
        {
            area = players[army.PlayerId].Pen;
            center = new FieldNumber(army.UnitCount.ToString(CultureInfo.InvariantCulture), area.Value, Leaving: army.UnitsLeaving.Total == army.UnitCount);
            foot = field.Matter > 0 && ShowsWhatItStandsOn(army, field.Viewer)
                ? new FootNumber(FieldNumber.MatterText(field.Matter), Pen.Ink, Marker.Matter)
                : null;
        }
        else if (field.Matter > 0)
        {
            center = new FieldNumber(FieldNumber.MatterText(field.Matter), Pen.Ink, NumberWeight.Quiet, Marker.Matter);
        }

        // Where nobody stands, the ring tells what is in training or ordered there.
        FieldOwner? mixed = army ?? SharedChannels.Most(field, owner => owner.UnitsComing.Total);
        return new FieldChannels(field.Hexagon)
        {
            Center = center,
            Foot = foot,
            Ring = mixed is null ? null : SharedChannels.Ring(mixed, players[mixed.PlayerId].Pen),
            Area = area,
            Border = SharedChannels.Border(field, players)
        };
    }

    // A watcher is on no side: the matter stands under the units of everybody.
    private static bool ShowsWhatItStandsOn(FieldOwner army, Viewer viewer) => viewer switch
    {
        SeatedPlayer => viewer.Owns(army),
        Watcher => true
    };
}
