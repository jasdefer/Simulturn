using System.Collections.Immutable;
using System.Globalization;
using Simulturn.Core.Assessment;
using Simulturn.Core.Rules.Extensions;
using Simulturn.Core.Rules.Model;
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
        return
        [
            .. state.Hexagons.Select(hexagon => Field(
                hexagon,
                players,
                [
                    .. state.PlayerIds.Select(seat => (seat, state.PlayerStates[seat].Armies.GetValueOrDefault(hexagon, Army.Empty).Total)),
                    (Neutral.Id, state.NeutralArmies.GetValueOrDefault(hexagon, Army.Empty).Total)
                ],
                state.RemainingMatter.GetValueOrDefault(hexagon),
                [.. state.PlayerIds.Select(seat => (seat, state.PlayerStates[seat].Compounds.GetValueOrDefault(hexagon, Compound.Empty).Sum()))],
                [.. state.PlayerIds.Select(seat => (seat, state.PlayerStates[seat].Constructions.On(hexagon).Sum()))]))
        ];
    }

    /// <summary>
    /// The fields as the player of the sheet knows them, sorted by hexagon: what it sees, and with its
    /// age what it saw before or what the map started with. The constructions of an opponent are
    /// never seen.
    /// </summary>
    public static ImmutableArray<FieldChannels> Of(PlayerSheet sheet, IReadOnlyDictionary<string, PlayerLabel> players)
    {
        return [.. sheet.View.GameSettings.Hexagons.Select(hexagon => Field(sheet, players, hexagon))];
    }

    private static FieldChannels Field(PlayerSheet sheet, IReadOnlyDictionary<string, PlayerLabel> players, Hexagon hexagon)
    {
        string own = sheet.View.PlayerId;
        PlayerState player = sheet.View.PlayerState;
        Known<ImmutableDictionary<string, int>> units = sheet.Knowledge.Units(hexagon);
        Known<int> matter = sheet.Knowledge.Matter(hexagon);
        Known<ImmutableDictionary<string, Compound>> buildings = sheet.Knowledge.Buildings(hexagon);

        FieldChannels field = Field(
            hexagon,
            players,
            [
                .. sheet.View.PlayerIds.Append(Neutral.Id).Select(owner => (owner, owner == own
                    ? player.Armies.GetValueOrDefault(hexagon, Army.Empty).Total
                    : units.Value.GetValueOrDefault(owner)))
            ],
            matter.Value,
            [
                .. sheet.View.PlayerIds.Select(owner => (owner, owner == own
                    ? player.Compounds.GetValueOrDefault(hexagon, Compound.Empty).Sum()
                    : buildings.Value.GetValueOrDefault(owner, Compound.Empty).Sum()))
            ],
            [(own, player.Constructions.On(hexagon).Sum())]);

        // The age belongs to what the field shows: the number in the middle, or without one the
        // border. What is your own is always seen now, and a field that shows nothing has no age.
        bool showsUnits = field.Area is not null;
        bool showsWhatIsNotYours = field.Center is not null || field.Border is { } border && border.Pen != players[own].Pen;
        int age = showsWhatIsNotYours ? sheet.Age(showsUnits ? units.SeenIn : matter.SeenIn) : 0;
        return age > 0 ? field with { Age = age } : field;
    }

    private static FieldChannels Field(
        Hexagon hexagon,
        IReadOnlyDictionary<string, PlayerLabel> players,
        ImmutableArray<(string Owner, int Count)> units,
        int matter,
        ImmutableArray<(string Owner, int Count)> buildings,
        ImmutableArray<(string Owner, int Count)> constructions)
    {
        (string Owner, int Count) army = units.MaxBy(x => x.Count);

        FieldNumber? center = null;
        Pen? area = null;
        if (army.Count > 0)
        {
            center = new FieldNumber(army.Count.ToString(CultureInfo.InvariantCulture), players[army.Owner].Pen);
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
            Border = Border(players, buildings, LineKind.Solid) ?? Border(players, constructions, LineKind.Dashed)
        };
    }

    private static FieldBorder? Border(IReadOnlyDictionary<string, PlayerLabel> players, ImmutableArray<(string Owner, int Count)> built, LineKind kind)
    {
        (string Owner, int Count) most = built.MaxBy(x => x.Count);
        return most.Count > 0 ? new FieldBorder(players[most.Owner].Pen, kind) : null;
    }
}
