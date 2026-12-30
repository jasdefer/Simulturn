using Simulturn.Bots.Catalog;
using Simulturn.Core.Setup;
using Simulturn.Test.Common;

namespace Simulturn.Bots.Test;

/// <summary>
/// What the tests that play whole matches play them on, beside <see cref="MapCases"/>. Every map type
/// and every bot of the catalog is a test case of its own, so the matches run side by side and a failure
/// names its case.
/// </summary>
public sealed class MatchCases
{
    public static IEnumerable<Func<(MapType Map, BotEntry Opponent)>> MapTypesAgainstEveryBot()
    {
        return MapCases.MapTypes().SelectMany(map => BotCatalog.All.Select(bot => new Func<(MapType, BotEntry)>(() => (map, bot))));
    }
}
