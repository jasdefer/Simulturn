using Simulturn.Core.Rules.Model;
using Simulturn.Core.Setup;

namespace Simulturn.Lab.Arena;

/// <summary>
/// A map type by name. <paramref name="Create"/> builds the settings of a game for a seed;
/// the same seed gives the same map.
/// </summary>
public sealed record ArenaMap(string Name, Func<int, GameSettings> Create);

/// <summary>
/// The map types of the arena, for two players, with the standard rules: every <see cref="MapType"/>
/// a real game can have, once more nearly the same (<see cref="NearMaps"/>) and once more with maps
/// that vary (<see cref="VariedMaps"/>). The first are the maps people play, the second say how bots
/// do on them without repeating a game, the third how strong they are anywhere.
/// </summary>
public static class ArenaMaps
{
    public static ImmutableArray<ArenaMap> Standard { get; } =
    [
        .. Enum.GetValues<MapType>().Select(type => new ArenaMap(type.ToString(), seed => DefaultSettings.Create(MapGeneratorOptions.Of(type) with { Seed = seed })))
    ];

    public static ImmutableArray<ArenaMap> Near { get; } =
    [
        .. Enum.GetValues<MapType>().Select(type => new ArenaMap($"Near{type}", seed => NearMaps.Create(type, seed)))
    ];

    public static ImmutableArray<ArenaMap> Varied { get; } =
    [
        .. Enum.GetValues<MapType>().Select(type => new ArenaMap($"Varied{type}", seed => VariedMaps.Create(type, seed)))
    ];

    public static ImmutableArray<ArenaMap> All { get; } = [.. Standard, .. Near, .. Varied];
}
