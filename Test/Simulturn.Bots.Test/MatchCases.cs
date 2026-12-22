using Simulturn.Bots.Catalog;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Setup;

namespace Simulturn.Bots.Test;

/// <summary>
/// What the tests that play whole matches play them on. Every map type and every bot of the catalog
/// is a test case of its own, so the matches run side by side and a failure names its case.
/// </summary>
public sealed class MatchCases
{
    public static IEnumerable<string> MapNames() => MapGeneratorOptions.Playable.Select(x => x.Name);

    public static IEnumerable<string> BotNames() => BotCatalog.All.Select(x => x.Name);

    public static GameSettings SettingsOf(string map, int seed)
    {
        return DefaultSettings.Create(MapGeneratorOptions.Playable.Single(x => x.Name == map).Options with { Seed = seed });
    }
}
