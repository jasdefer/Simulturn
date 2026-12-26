using Simulturn.Core.Rules.Model;
using Simulturn.Core.Setup;

namespace Simulturn.Lab.Arena;

/// <summary>
/// A map type by name. <paramref name="Create"/> builds the settings of a game for a seed;
/// the same seed gives the same map.
/// </summary>
public sealed record ArenaMap(string Name, Func<int, GameSettings> Create);

/// <summary>
/// The map types of the arena: every <see cref="MapType"/> a real game can have, for two players, with the standard rules.
/// </summary>
public static class ArenaMaps
{
    public static ImmutableArray<ArenaMap> All { get; } =
    [
        .. Enum.GetValues<MapType>().Select(type => new ArenaMap(type.ToString(), seed => DefaultSettings.Create(MapGeneratorOptions.Of(type) with { Seed = seed })))
    ];
}
