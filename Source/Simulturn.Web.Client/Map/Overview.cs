using System.Collections.Immutable;
using System.Globalization;
using Simulturn.Core.Rules.Extensions;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.Map;

/// <summary>
/// The view Overview of the legend: the view Matter with the units on top. The center holds the
/// units of a field, else its matter, the area is the colour of whoever stands there, else the
/// highlighter of matter, and the border of whoever built there, dashed while nothing is finished.
/// </summary>
public static class Overview
{
    /// <summary>
    /// The fields of a full state, sorted by hexagon. Where several players stand or build on one
    /// field, the field shows the one with the most; the others are left to the detail of a field.
    /// </summary>
    public static ImmutableArray<FieldChannels> Of(GameState state, IReadOnlyDictionary<string, Pen> pens)
    {
        ImmutableArray<string> seats = state.GameSettings.SeatOrder();
        return [.. state.Hexagons.Order().Select(hexagon => Field(state, seats, pens, hexagon))];
    }

    /// <summary>
    /// An amount of matter short enough for a field: whole below a thousand, then in thousands,
    /// with one decimal below ten thousand. It is cut and never rounded up, so a field never
    /// shows more than it has.
    /// </summary>
    public static string MatterText(int matter)
    {
        if (matter < 1000)
        {
            return matter.ToString(CultureInfo.InvariantCulture);
        }
        if (matter < 10000)
        {
            int tenths = matter / 100;
            return string.Create(CultureInfo.InvariantCulture, $"{tenths / 10}{(tenths % 10 == 0 ? "" : "." + tenths % 10)}k");
        }
        return string.Create(CultureInfo.InvariantCulture, $"{matter / 1000}k");
    }

    private static FieldChannels Field(GameState state, ImmutableArray<string> seats, IReadOnlyDictionary<string, Pen> pens, Hexagon hexagon)
    {
        (string Owner, int Units) army = seats
            .Select(seat => (seat, state.PlayerStates[seat].Armies.GetValueOrDefault(hexagon, Army.Empty).Total))
            .Append((Neutral.Id, state.NeutralArmies.GetValueOrDefault(hexagon, Army.Empty).Total))
            .MaxBy(x => x.Total);
        int matter = state.RemainingMatter.GetValueOrDefault(hexagon);

        FieldNumber? center = null;
        FieldArea? area = null;
        if (army.Units > 0)
        {
            center = new FieldNumber(army.Units.ToString(CultureInfo.InvariantCulture), pens[army.Owner]);
            area = new Wash(pens[army.Owner]);
        }
        else if (matter > 0)
        {
            center = new FieldNumber(MatterText(matter), Pen.Ink);
            area = new MatterMarker();
        }

        return new FieldChannels(hexagon)
        {
            Center = center,
            Area = area,
            Border = Border(state, seats, pens, hexagon)
        };
    }

    private static FieldBorder? Border(GameState state, ImmutableArray<string> seats, IReadOnlyDictionary<string, Pen> pens, Hexagon hexagon)
    {
        (string Owner, int Buildings) built = seats
            .Select(seat => (seat, Count(state.PlayerStates[seat].Compounds.GetValueOrDefault(hexagon, Compound.Empty))))
            .MaxBy(x => x.Item2);
        if (built.Buildings > 0)
        {
            return new FieldBorder(pens[built.Owner], LineKind.Solid);
        }

        (string Owner, int Buildings) started = seats
            .Select(seat => (seat, Count(state.PlayerStates[seat].Constructions.On(hexagon))))
            .MaxBy(x => x.Item2);
        return started.Buildings > 0 ? new FieldBorder(pens[started.Owner], LineKind.Dashed) : null;
    }

    private static int Count(Compound compound) => Enum.GetValues<Building>().Sum(building => compound[building]);
}
