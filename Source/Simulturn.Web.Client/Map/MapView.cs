using System.Collections.Immutable;
using Simulturn.Core.Rules.Model;
using Simulturn.Web.Client.Sheets;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.Map;

/// <summary>
/// What the map shows of the game. Every view is a function that fills the channels of a field from
/// what is known of it.
/// </summary>
public enum MapView
{
    /// <summary>Who stands and builds where, and the matter: the view a turn is played in.</summary>
    Overview,

    /// <summary>The matter left on every field.</summary>
    Matter
}

public static class MapViews
{
    /// <summary>
    /// The view a key changes to, or null for a key of something else.
    /// </summary>
    public static MapView? OfKey(string key)
    {
        return Enum.GetValues<MapView>().Cast<MapView?>().FirstOrDefault(view => view!.Value.Key == key);
    }

    extension(MapView view)
    {
        /// <summary>
        /// The name of the view as it is written on the table.
        /// </summary>
        public string Label => view switch
        {
            MapView.Overview => "Map",
            MapView.Matter => "Matter",
            _ => throw new ArgumentOutOfRangeException(nameof(view), view, "Unknown view.")
        };

        /// <summary>
        /// The key that changes to the view.
        /// </summary>
        public string Key => view switch
        {
            MapView.Overview => "1",
            MapView.Matter => "2",
            _ => throw new ArgumentOutOfRangeException(nameof(view), view, "Unknown view.")
        };

        /// <summary>
        /// The class of the paper its tab is made of: the colour of its highlighter, if it has one.
        /// </summary>
        public string Paper => view switch
        {
            MapView.Overview => "plain-paper",
            MapView.Matter => "matter-paper",
            _ => throw new ArgumentOutOfRangeException(nameof(view), view, "Unknown view.")
        };

        /// <summary>
        /// What the view shows of the fields, in their order.
        /// </summary>
        /// <param name="orders">What the player who looks ordered in the turn, per field; a watcher has none.</param>
        public ImmutableArray<FieldChannels> Fields(IEnumerable<KnownField> fields, IReadOnlyDictionary<string, PlayerLabel> players, IReadOnlyDictionary<Hexagon, FieldOrders>? orders = null)
        {
            return [.. fields.Select(field => view.Field(field, players, orders?.GetValueOrDefault(field.Hexagon) ?? FieldOrders.None))];
        }

        private FieldChannels Field(KnownField field, IReadOnlyDictionary<string, PlayerLabel> players, FieldOrders orders) => view switch
        {
            MapView.Overview => Overview.Of(field, players, orders),
            MapView.Matter => MatterView.Of(field, players, orders),
            _ => throw new ArgumentOutOfRangeException(nameof(view), view, "Unknown view.")
        };
    }
}
