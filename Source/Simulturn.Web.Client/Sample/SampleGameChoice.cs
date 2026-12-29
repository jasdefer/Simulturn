using System.Collections.Immutable;
using System.Globalization;
using Simulturn.Bots.Catalog;
using Simulturn.Core.Setup;

namespace Simulturn.Web.Client.Sample;

/// <summary>
/// Which game an address asks for: the map and one bot of the catalog per seat, in seat order.
/// </summary>
/// <param name="OpenTurn">
/// The turn from which on whoever sits at the table plays the first seat in place of its bot; null for a
/// game the bots play to its end, only to look at.
/// </param>
public sealed record SampleGameChoice(MapGeneratorOptions Map, ImmutableArray<string> BotNames, int? OpenTurn = null)
{
    public static SampleGameChoice Default { get; } = new(MapGeneratorOptions.Guarded, ["rules", "random"]);

    /// <summary>
    /// The choice written in an address: the name of a playable map, its seed, the bots, separated by
    /// commas, and the open turn. A value that is missing or names nothing known keeps the one of
    /// <see cref="Default"/>, so every address gives a game.
    /// </summary>
    public static SampleGameChoice Of(string? mapName, string? seed, string? botNames, string? openTurn = null)
    {
        MapGeneratorOptions map = FindMapType(mapName) is MapType type ? MapGeneratorOptions.Of(type) : Default.Map;
        if (int.TryParse(seed, NumberStyles.Integer, CultureInfo.InvariantCulture, out int mapSeed))
        {
            map = map with { Seed = mapSeed };
        }

        ImmutableArray<string> bots = [.. (botNames ?? "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)];
        bool known = bots.Length == map.PlayerIds.Length && bots.All(name => BotCatalog.All.Any(entry => entry.Name == name));
        int? turn = int.TryParse(openTurn, NumberStyles.None, CultureInfo.InvariantCulture, out int asked) ? asked : null;
        return new SampleGameChoice(map, known ? bots : Default.BotNames, turn);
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
