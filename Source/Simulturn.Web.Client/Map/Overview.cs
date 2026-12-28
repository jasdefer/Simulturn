using System.Collections.Immutable;
using System.Globalization;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Web.Client.Sheets;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.Map;

/// <summary>
/// The view Overview of the legend: the view Matter with the units on top. The center holds the
/// units of a field, else its matter, quiet and on the highlighter of matter. The ring is the mix of
/// the units with what is in training, where the types are known; the foot the matter your own units
/// stand on. The area is the colour of whoever stands there, the border of whoever built there,
/// dashed while nothing is finished. Where several players stand or build on one field, the field
/// shows the one with the most; the others are left to the detail of a field.
/// </summary>
public static class Overview
{
    /// <summary>
    /// The fields of a full state, sorted by hexagon. A watcher is on no side: the matter stands
    /// under the units of everybody.
    /// </summary>
    public static ImmutableArray<FieldChannels> Of(GameState state, IReadOnlyDictionary<string, PlayerLabel> players)
    {
        return [.. state.Hexagons.Select(hexagon => Field(KnownField.Of(state, hexagon), players, _ => true))];
    }

    /// <summary>
    /// The fields as the player of the sheet knows them, sorted by hexagon: what it sees, and with its
    /// age what it saw before or what the map started with.
    /// </summary>
    public static ImmutableArray<FieldChannels> Of(PlayerSheet sheet, IReadOnlyDictionary<string, PlayerLabel> players)
    {
        return [.. sheet.View.GameSettings.Hexagons.Select(hexagon => Field(KnownField.Of(sheet, hexagon), players, owner => owner.PlayerId == sheet.View.PlayerId))];
    }

    private static FieldChannels Field(KnownField field, IReadOnlyDictionary<string, PlayerLabel> players, Func<FieldOwner, bool> standsOnMatter)
    {
        FieldNumber? center = null;
        FieldNumber? foot = null;
        Pen? area = null;
        FieldOwner? army = SharedChannels.Most(field, owner => owner.UnitCount);
        if (army is not null)
        {
            area = players[army.PlayerId].Pen;
            center = new FieldNumber(army.UnitCount.ToString(CultureInfo.InvariantCulture), area.Value);
            foot = standsOnMatter(army) ? Matter(field) : null;
        }
        else
        {
            center = Matter(field);
        }

        // Where nobody stands, the ring tells what is in training there.
        FieldOwner? mixed = army ?? SharedChannels.Most(field, owner => owner.UnitsInTraining.Total);
        FieldBorder? border = SharedChannels.Border(field, players);
        return new FieldChannels(field.Hexagon)
        {
            Center = center,
            Foot = foot,
            Ring = mixed is null ? null : SharedChannels.Ring(mixed, players[mixed.PlayerId].Pen),
            Area = area,
            Border = border,
            Age = SharedChannels.Age(center, border, army is null ? field.Seen : field.UnitsSeen)
        };
    }

    private static FieldNumber? Matter(KnownField field)
    {
        return field.Matter > 0
            ? new FieldNumber(FieldNumber.MatterText(field.Matter), Pen.Ink, NumberWeight.Quiet, Marker.Matter)
            : null;
    }
}
