using System.Collections.Immutable;
using Simulturn.Web.Client.Map;
using Simulturn.Web.Client.Sheets;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.GameTable;

/// <summary>
/// The small map beside an event of the log. It says where on the map it was and who held which field in
/// that turn, with units or with buildings, and nothing else: numbers and hatching could not be read so small.
/// </summary>
public static class WhereItWas
{
    public static ImmutableArray<FieldChannels> Fields(PlayerSheet sheet, IReadOnlyDictionary<string, PlayerLabel> players)
    {
        return [.. MapView.Overview.Fields(KnownField.All(sheet), players).Select(field => new FieldChannels(field.Hexagon) { Area = field.Area ?? field.Border?.Pen })];
    }
}
