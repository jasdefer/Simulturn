using System.Collections.Immutable;
using System.Globalization;
using Simulturn.Bots.Catalog;
using Simulturn.Core.Setup;

namespace Simulturn.Web.Client.Sample;

/// <summary>
/// Which sample game is played: the map and one bot of the catalog per seat, in seat order.
/// </summary>
public sealed record SampleGameChoice(MapGeneratorOptions Map, ImmutableArray<string> BotNames)
{
    public static SampleGameChoice Default { get; } = new(MapGeneratorOptions.Guarded, ["rules", "random"]);

    /// <summary>
    /// The choice written in an address: the name of a playable map, its seed and the bots,
    /// separated by commas. A value that is missing or names nothing known keeps the one of
    /// <see cref="Default"/>, so every address gives a game.
    /// </summary>
    public static SampleGameChoice Of(string? mapName, string? seed, string? botNames)
    {
        MapGeneratorOptions map = FindMapType(mapName) is MapType type ? MapGeneratorOptions.Of(type) : Default.Map;
        if (int.TryParse(seed, NumberStyles.Integer, CultureInfo.InvariantCulture, out int mapSeed))
        {
            map = map with { Seed = mapSeed };
        }

        ImmutableArray<string> bots = [.. (botNames ?? "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)];
        bool known = bots.Length == map.PlayerIds.Length && bots.All(name => BotCatalog.All.Any(entry => entry.Name == name));
        return new SampleGameChoice(map, known ? bots : Default.BotNames);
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
