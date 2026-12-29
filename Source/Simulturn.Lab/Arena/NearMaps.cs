using Simulturn.Bots.Catalog;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Setup;

namespace Simulturn.Lab.Arena;

/// <summary>
/// The maps people play with their matter moved by up to five percent, so that they are nearly the
/// same maps but not the same games. The presets themselves give bots without dice only a handful
/// of games, too few to see that a bot is weak on just these maps.
/// </summary>
public static class NearMaps
{
    /// <summary>
    /// The standard rules on nearly the preset of the type. The same seed always gives the same map.
    /// </summary>
    public static GameSettings Create(MapType type, int seed)
    {
        // Seeds that lie next to each other must not give maps that are alike.
        Random random = new(Seating.BotSeed(seed, (int)type));
        MapGeneratorOptions preset = MapGeneratorOptions.Of(type);
        MapGeneratorOptions options = preset with
        {
            Seed = seed,
            StartHexagonMatter = Near(preset.StartHexagonMatter),
            ExpansionMatter = Near(preset.ExpansionMatter),
            CenterMatter = preset.CenterMatter is int center ? Near(center) : null
        };
        return DefaultSettings.Create(options, Near(DefaultSettings.DefaultStartMatter));

        int Near(int matter) => random.Next(matter * 95 / 100, (matter * 105 / 100) + 1);
    }
}
