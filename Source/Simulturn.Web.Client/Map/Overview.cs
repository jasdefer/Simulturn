using System.Collections.Immutable;
using System.Globalization;
using Simulturn.Core.Rules.Extensions;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.Map;

/// <summary>
/// The view Overview of the legend: the view Matter with the units on top. The center holds the
/// units of a field, else its matter, quiet and on the highlighter of matter. The area is the
/// colour of whoever stands there, the border of whoever built there, dashed while nothing is finished.
/// </summary>
public static class Overview
{
    /// <summary>
    /// The fields of a full state, sorted by hexagon. Where several players stand or build on one
    /// field, the field shows the one with the most; the others are left to the detail of a field.
    /// </summary>
    public static ImmutableArray<FieldChannels> Of(GameState state, IReadOnlyDictionary<string, PlayerLabel> players)
    {
        ImmutableArray<string> seats = state.GameSettings.SeatOrder();
        return [.. state.GameSettings.HexagonSettings.Keys.Order().Select(hexagon => Field(state, seats, players, hexagon))];
    }

    private static FieldChannels Field(GameState state, ImmutableArray<string> seats, IReadOnlyDictionary<string, PlayerLabel> players, Hexagon hexagon)
    {
        (string Owner, int Units) army = seats
            .Select(seat => (seat, state.PlayerStates[seat].Armies.GetValueOrDefault(hexagon, Army.Empty).Total))
            .Append((Neutral.Id, state.NeutralArmies.GetValueOrDefault(hexagon, Army.Empty).Total))
            .MaxBy(x => x.Total);
        int matter = state.RemainingMatter.GetValueOrDefault(hexagon);

        FieldNumber? center = null;
        Pen? area = null;
        if (army.Units > 0)
        {
            center = new FieldNumber(army.Units.ToString(CultureInfo.InvariantCulture), players[army.Owner].Pen);
            area = players[army.Owner].Pen;
        }
        else if (matter > 0)
        {
            center = new FieldNumber(FieldNumber.MatterText(matter), Pen.Ink, NumberWeight.Quiet, Marker.Matter);
        }

        return new FieldChannels(hexagon)
        {
            Center = center,
            Area = area,
            Border = Border(state, seats, players, hexagon)
        };
    }

    private static FieldBorder? Border(GameState state, ImmutableArray<string> seats, IReadOnlyDictionary<string, PlayerLabel> players, Hexagon hexagon)
    {
        (string Owner, int Buildings) built = seats
            .Select(seat => (seat, state.PlayerStates[seat].Compounds.GetValueOrDefault(hexagon, Compound.Empty).Sum()))
            .MaxBy(x => x.Item2);
        if (built.Buildings > 0)
        {
            return new FieldBorder(players[built.Owner].Pen, LineKind.Solid);
        }

        (string Owner, int Buildings) started = seats
            .Select(seat => (seat, state.PlayerStates[seat].Constructions.On(hexagon).Sum()))
            .MaxBy(x => x.Item2);
        return started.Buildings > 0 ? new FieldBorder(players[started.Owner].Pen, LineKind.Dashed) : null;
    }
}
