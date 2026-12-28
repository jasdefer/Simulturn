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
    public static FieldChannels Of(KnownField field, IReadOnlyDictionary<string, PlayerLabel> players)
    {
        FieldNumber? center = field.StartMatter > 0
            ? new FieldNumber(FieldNumber.MatterText(field.Matter), Pen.Ink, Marker: field.Matter > 0 ? Marker.Matter : null)
            {
                MarkedShare = (double)field.Matter / field.StartMatter
            }
            : null;
        return new FieldChannels(field.Hexagon)
        {
            Center = center,
            Border = SharedChannels.Border(field, players),
            Age = SharedChannels.Age(field, center, field.Seen)
        };
    }
}
