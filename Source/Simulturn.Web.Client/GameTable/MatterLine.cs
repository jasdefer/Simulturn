using Simulturn.Web.Client.Map;

namespace Simulturn.Web.Client.GameTable;

/// <summary>
/// The matter of a field over the game as a line.
/// </summary>
public static class MatterLine
{
    /// <summary>
    /// The line up to the last known turn as the <c>d</c> of a path. The whole width is the whole
    /// game, the whole height the matter at the start.
    /// </summary>
    public static string Path(FieldHistory history, double width, double height)
    {
        double start = Math.Max(1, history.Matter[0]);
        double lastTurn = Math.Max(1, history.LastTurn);
        IEnumerable<string> points = history.Matter
            .Select((matter, turn) => Sketch.Point(new ScreenPoint(turn / lastTurn * width, height * (1 - matter / start))));
        return "M" + string.Join('L', points);
    }
}
