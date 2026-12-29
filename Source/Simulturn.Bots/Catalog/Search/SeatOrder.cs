using System.Runtime.CompilerServices;
using Simulturn.Core.Rules.Model;

namespace Simulturn.Bots.Catalog.Search;

/// <summary>
/// The order in which a player goes through hexagons that are equally good. By the order of the
/// hexagons themselves a player would go ahead on one seat and hold back on the other one, on a
/// map that is the same for both.
/// </summary>
internal static class SeatOrder
{
    private static readonly ConditionalWeakTable<GameSettings, Dictionary<string, Comparison<Hexagon>>> _seats = [];

    /// <summary>
    /// The order of the hexagons themselves, the same for every player.
    /// </summary>
    public static Comparison<Hexagon> Plain { get; } = (x, y) => x.CompareTo(y);

    /// <summary>
    /// The order of the hexagons as the player sees them, with the map turned so that every player
    /// starts on the same side: what lies further ahead comes first.
    /// </summary>
    public static Comparison<Hexagon> Of(GameSettings settings, string playerId)
    {
        return _seats.GetValue(settings, x => x.PlayerIds.ToDictionary(id => id, id => FromSeat(x, id)))[playerId];
    }

    private static Comparison<Hexagon> FromSeat(GameSettings settings, string playerId)
    {
        Hexagon start = settings.Hexagons.First(x => settings.HexagonSettings[x].PlayerInitialization?.StartingPlayerId == playerId);
        int sixths = Enumerable.Range(0, 6).MaxBy(x => start.Rotate(x));
        return (x, y) => x.Rotate(sixths).CompareTo(y.Rotate(sixths));
    }
}
