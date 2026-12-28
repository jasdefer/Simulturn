using Simulturn.Web.Client.Drawing;

namespace Simulturn.Web.Client.GameTable;

/// <summary>
/// A value over the turns of a game as a line.
/// </summary>
public static class TurnLine
{
    /// <summary>
    /// The line as the <c>d</c> of a path, one point per value from the start on. The last
    /// value lies at the right edge: how long the game goes on is not known while it is played. The
    /// whole height is the value <paramref name="top"/>.
    /// </summary>
    public static string Path(IReadOnlyList<int> values, int top, double width, double height)
    {
        double lastTurn = Math.Max(1, values.Count - 1);
        double most = Math.Max(1, top);
        IEnumerable<string> points = values
            .Select((value, turn) => Sketch.Point(new ScreenPoint(turn / lastTurn * width, height * (1 - value / most))));
        return "M" + string.Join('L', points);
    }
}
