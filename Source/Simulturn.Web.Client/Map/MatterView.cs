using System.Collections.Immutable;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Web.Client.Sheets;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.Map;

/// <summary>
/// The view Matter of the legend: the matter left on every field that ever had some, whoever stands
/// there. The stroke of the highlighter is as long as the share that is left of the start, a field
/// that is used up has none. The border is the one of the <see cref="Overview"/>.
/// </summary>
public static class MatterView
{
    /// <summary>
    /// The fields of a full state, sorted by hexagon.
    /// </summary>
    public static ImmutableArray<FieldChannels> Of(GameState state, IReadOnlyDictionary<string, PlayerLabel> players)
    {
        return [.. state.Hexagons.Select(hexagon => Field(KnownField.Of(state, hexagon), players))];
    }

    /// <summary>
    /// The fields as the player of the sheet knows them, sorted by hexagon.
    /// </summary>
    public static ImmutableArray<FieldChannels> Of(PlayerSheet sheet, IReadOnlyDictionary<string, PlayerLabel> players)
    {
        return [.. sheet.View.GameSettings.Hexagons.Select(hexagon => Field(KnownField.Of(sheet, hexagon), players))];
    }

    private static FieldChannels Field(KnownField field, IReadOnlyDictionary<string, PlayerLabel> players)
    {
        FieldNumber? center = field.StartMatter > 0
            ? new FieldNumber(FieldNumber.MatterText(field.Matter), Pen.Ink, Marker: field.Matter > 0 ? Marker.Matter : null)
            {
                MarkedShare = (double)field.Matter / field.StartMatter
            }
            : null;
        FieldBorder? border = SharedChannels.Border(field, players);
        return new FieldChannels(field.Hexagon)
        {
            Center = center,
            Border = border,
            Age = SharedChannels.Age(center, border, field.Seen)
        };
    }
}
