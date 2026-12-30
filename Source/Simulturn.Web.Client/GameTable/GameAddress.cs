using System.Collections.Immutable;
using System.Globalization;
using Simulturn.Bots.Catalog;
using Simulturn.Core.Setup;

namespace Simulturn.Web.Client.GameTable;

/// <summary>
/// Which game an address asks for: the map and one bot of the catalog per seat, in seat order.
/// </summary>
/// <param name="TakeOverTurn">
/// The turn from which on whoever sits at the table plays the first seat in place of its bot; null for a
/// game the bots play to its end, only to look at.
/// </param>
public sealed record GameAddress(MapGeneratorOptions Map, ImmutableArray<string> BotNames, int? TakeOverTurn = null)
{
    public static GameAddress Default { get; } = new(MapGeneratorOptions.Guarded, ["rules", "random"]);

    /// <summary>
    /// The game the parts of an address name: a playable map, its seed, the bots, separated by commas,
    /// and the turn to take over at. A value that is missing or names nothing known keeps the one of
    /// <see cref="Default"/>, so every address gives a game.
    /// </summary>
    public static GameAddress Of(string? mapName, string? seed, string? botNames, string? takeOverTurn = null)
    {
        MapGeneratorOptions map = FindMapType(mapName) is MapType type ? MapGeneratorOptions.Of(type) : Default.Map;
        if (int.TryParse(seed, NumberStyles.Integer, CultureInfo.InvariantCulture, out int mapSeed))
        {
            map = map with { Seed = mapSeed };
        }

        ImmutableArray<string> bots = [.. (botNames ?? "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)];
        bool known = bots.Length == map.PlayerIds.Length && bots.All(name => BotCatalog.All.Any(entry => entry.Name == name));
        int? turn = int.TryParse(takeOverTurn, NumberStyles.None, CultureInfo.InvariantCulture, out int asked) ? asked : null;
        return new GameAddress(map, known ? bots : Default.BotNames, turn);
    }

    /// <summary>
    /// By name and not with <see cref="Enum.TryParse{TEnum}(string, out TEnum)"/>, which takes numbers too.
    /// </summary>
    private static MapType? FindMapType(string? name)
    {
        return Enum.GetValues<MapType>()
            .Cast<MapType?>()
            .FirstOrDefault(x => string.Equals(x.ToString(), name, StringComparison.OrdinalIgnoreCase));
    }
}
