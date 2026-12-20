using Simulturn.Core.Rules.Model;
using Simulturn.Core.Setup;

namespace Simulturn.Lab.Arena;

/// <summary>
/// A map type by name. <paramref name="Create"/> builds the settings of a game for a seed;
/// the same seed gives the same map.
/// </summary>
public sealed record ArenaMap(string Name, Func<int, GameSettings> Create);

/// <summary>
/// The map types of the arena: the map types a real game can have
/// (<see cref="MapGeneratorOptions.Playable"/>), for two players, with the standard rules.
/// </summary>
public static class ArenaMaps
{
    public static ImmutableArray<ArenaMap> All { get; } =
    [
        .. MapGeneratorOptions.Playable.Select(map => new ArenaMap(map.Name, seed => DefaultSettings.Create(map.Options with { Seed = seed })))
    ];
}
