using Simulturn.Bots.Catalog;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Setup;

namespace Simulturn.Lab.Arena;

/// <summary>
/// Maps of a type that differ in more than the place of the expansions: the size, the matter, the
/// guards and what the players start with follow from the seed too. The presets give few different
/// maps whatever the seed (<see cref="MapType.HomeOnly"/> one, the others eight each), so bots
/// without dice play the same few games on them. Here every seed is another game.
/// </summary>
public static class VariedMaps
{
    /// <summary>
    /// The standard rules on a map of the type. The same seed always gives the same map.
    /// </summary>
    public static GameSettings Create(MapType type, int seed)
    {
        // Seeds that lie next to each other must not give maps that are alike.
        Random random = new(Seating.BotSeed(seed, (int)type));
        MapGeneratorOptions options = MapGeneratorOptions.Of(type) with
        {
            Seed = seed,
            StartArmy = new Army() { Dot = (short)Roll(4, 7) }
        };
        int startMatter = Roll(35, 80) * 10;
        if (type == MapType.HomeOnly)
        {
            options = options with { Radius = Roll(2, 3), StartHexagonMatter = Roll(60, 160) * 100 };
            return DefaultSettings.Create(options, startMatter);
        }

        bool isWide = Roll(1, 4) == 1;
        options = options with
        {
            Radius = isWide ? 4 : 3,
            StartRing = isWide ? Roll(3, 4) : null,
            StartHexagonMatter = Roll(6, 16) * 500,
            ExpansionsPerPlayer = Roll(1, 2),
            MaxExpansionDistance = Roll(2, 3),
            ExpansionMatter = Roll(10, 24) * 500,
            CenterMatter = Roll(6, 18) * 1000
        };
        if (type == MapType.Guarded)
        {
            options = options with
            {
                CenterGuard = new Army() { Triangle = (short)Roll(1, 3), Circle = (short)Roll(1, 3), Square = (short)Roll(1, 3) },
                ExpansionGuard = new Army() { Dot = (short)Roll(2, 6) }
            };
        }
        return DefaultSettings.Create(options, startMatter);

        int Roll(int lowest, int highest) => random.Next(lowest, highest + 1);
    }
}
