using Simulturn.Web.Client.Map;

namespace Simulturn.Web.Client.GameTable;

/// <summary>
/// A value over the turns of a game as a line.
/// </summary>
public static class TurnLine
{
    /// <summary>
    /// The line as the <c>d</c> of a path, one point per value from the start on. The whole width
    /// is the whole game, the whole height the value <paramref name="top"/>.
    /// </summary>
    public static string Path(IReadOnlyList<int> values, int lastTurn, int top, double width, double height)
    {
        double turns = Math.Max(1, lastTurn);
        double most = Math.Max(1, top);
        IEnumerable<string> points = values
            .Select((value, turn) => Sketch.Point(new ScreenPoint(turn / turns * width, height * (1 - value / most))));
        return "M" + string.Join('L', points);
    }
}
