using System.Collections.Immutable;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Web.Client.Sheets;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.Map;

/// <summary>
/// What the map shows of the game. Every view is a function that fills the channels of the fields.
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
        /// The fields as the player of the sheet knows them.
        /// </summary>
        public ImmutableArray<FieldChannels> Fields(PlayerSheet sheet, IReadOnlyDictionary<string, PlayerLabel> players) => view switch
        {
            MapView.Overview => Overview.Of(sheet, players),
            MapView.Matter => MatterView.Of(sheet, players),
            _ => throw new ArgumentOutOfRangeException(nameof(view), view, "Unknown view.")
        };

        /// <summary>
        /// The fields of a full state, for a watcher.
        /// </summary>
        public ImmutableArray<FieldChannels> Fields(GameState state, IReadOnlyDictionary<string, PlayerLabel> players) => view switch
        {
            MapView.Overview => Overview.Of(state, players),
            MapView.Matter => MatterView.Of(state, players),
            _ => throw new ArgumentOutOfRangeException(nameof(view), view, "Unknown view.")
        };
    }
}
