using System.Collections.Immutable;
using System.Globalization;
using Simulturn.Core.Rules.Extensions;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Web.Client.Drawing;
using Simulturn.Web.Client.Sheets;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.Map;

/// <summary>
/// The view Overview of the legend: the view Matter with the units on top. The center holds the
/// units of a field, else its matter, quiet and on the highlighter of matter. The area is the
/// colour of whoever stands there, the border of whoever built there, dashed while nothing is finished.
/// Where several players stand or build on one field, the field shows the one with the most; the
/// others are left to the detail of a field.
/// </summary>
public static class Overview
{
    /// <summary>
    /// The fields of a full state, sorted by hexagon.
    /// </summary>
    public static ImmutableArray<FieldChannels> Of(GameState state, IReadOnlyDictionary<string, PlayerLabel> players)
    {
        return [.. state.Hexagons.Select(hexagon => Field(KnownField.Of(state, hexagon), players))];
    }

    /// <summary>
    /// The fields as the player of the sheet knows them, sorted by hexagon: what it sees, and with its
    /// age what it saw before or what the map started with.
    /// </summary>
    public static ImmutableArray<FieldChannels> Of(PlayerSheet sheet, IReadOnlyDictionary<string, PlayerLabel> players)
    {
        return [.. sheet.View.GameSettings.Hexagons.Select(hexagon => Field(KnownField.Of(sheet, hexagon), players))];
    }

    private static FieldChannels Field(KnownField field, IReadOnlyDictionary<string, PlayerLabel> players)
    {
        FieldNumber? center = null;
        Pen? area = null;
        if (Most(field, owner => owner.UnitCount) is { } army)
        {
            area = players[army.PlayerId].Pen;
            center = new FieldNumber(army.UnitCount.ToString(CultureInfo.InvariantCulture), area.Value);
        }
        else if (field.Matter > 0)
        {
            center = new FieldNumber(FieldNumber.MatterText(field.Matter), Pen.Ink, NumberWeight.Quiet, Marker.Matter);
        }

        FieldBorder? border = null;
        if (Most(field, owner => owner.Buildings.Sum()) is { } built)
        {
            border = new FieldBorder(players[built.PlayerId].Pen, LineKind.Solid);
        }
        else if (Most(field, owner => owner.BuildingsInConstruction.Sum()) is { } building)
        {
            border = new FieldBorder(players[building.PlayerId].Pen, LineKind.Dashed);
        }

        // The age belongs to what the field shows: the number in the middle, or without one the
        // border. What is your own is always seen now, and a field that shows nothing has no age.
        bool showsWhatIsNotYours = center is not null || border is { } shown && shown.Pen != Pen.Own;
        int age = showsWhatIsNotYours ? (area is null ? field.Seen : field.UnitsSeen).Age : 0;
        return new FieldChannels(field.Hexagon)
        {
            Center = center,
            Area = area,
            Border = border,
            Age = age > 0 ? age : null
        };
    }

    /// <summary>
    /// The owner with the most of something, or null if nobody has any.
    /// </summary>
    private static FieldOwner? Most(KnownField field, Func<FieldOwner, int> count)
    {
        return field.Owners.Where(owner => count(owner) > 0).MaxBy(count);
    }
}
