using Simulturn.Web.Client.Sheets;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.Map;

/// <summary>
/// The view Matter of the legend: the matter left on every field that ever had some, whoever stands
/// there, in a bar as long as the matter of the start. The border is the one of the <see cref="Overview"/>.
/// </summary>
public static class MatterView
{
    public static FieldChannels Of(KnownField field, IReadOnlyDictionary<string, PlayerLabel> players, FieldOrders orders)
    {
        bool hadMatter = field.StartMatter > 0;
        FieldNumber? center = hadMatter ? new FieldNumber(FieldNumber.MatterText(field.Matter), Pen.Ink) : null;
        return new FieldChannels(field.Hexagon)
        {
            Center = center,
            Bar = hadMatter ? new FieldBar(Marker.Matter, (double)field.Matter / field.StartMatter) : null,
            Border = SharedChannels.Border(field, players, orders),
            Age = SharedChannels.Age(field, center, field.Seen)
        };
    }
}
