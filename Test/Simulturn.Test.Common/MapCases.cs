using Simulturn.Core.Setup;

namespace Simulturn.Test.Common;

/// <summary>
/// The maps of the tests that play whole games: every map type is a test case of its own, so the games
/// run side by side, a failure names its map, and a new map type is played by all of them.
/// </summary>
public static class MapCases
{
    public static IEnumerable<MapType> MapTypes() => Enum.GetValues<MapType>();
}
