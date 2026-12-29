using System.Collections.Immutable;
using Simulturn.Core.Rules.Model;
using Simulturn.Web.Client.Drawing;

namespace Simulturn.Web.Client.Map;

/// <summary>
/// Where a hexagon lies on the screen: pointy tops, the x axis to the right, the y axis down right.
/// </summary>
public static class HexLayout
{
    private static readonly double _sqrt3 = Math.Sqrt(3);

    public static ScreenPoint Center(Hexagon hexagon, double size)
    {
        return new ScreenPoint(size * _sqrt3 * (hexagon.X + hexagon.Y / 2.0), size * 1.5 * hexagon.Y);
    }

    /// <summary>
    /// The direction from one hexagon to another, in degrees as <see cref="ScreenPoint.Polar"/> takes them.
    /// </summary>
    public static double Degrees(Hexagon from, Hexagon to)
    {
        ScreenPoint start = Center(from, 1);
        ScreenPoint end = Center(to, 1);
        return Math.Atan2(end.Y - start.Y, end.X - start.X) * 180 / Math.PI;
    }

    /// <summary>
    /// The direction in words, for whoever does not see the arrow: the nearest of the six.
    /// </summary>
    public static string DirectionName(Hexagon from, Hexagon to)
    {
        int sixths = ((int)Math.Round(Degrees(from, to) / 60) + 6) % 6;
        return sixths switch
        {
            0 => "right",
            1 => "lower right",
            2 => "lower left",
            3 => "left",
            4 => "upper left",
            _ => "upper right"
        };
    }

    /// <summary>
    /// The six corners of a hexagon, clockwise on the screen and starting with the upper right one.
    /// </summary>
    public static ImmutableArray<ScreenPoint> CornerPoints(Hexagon hexagon, double size)
    {
        return CornerPoints(Center(hexagon, size), size);
    }

    /// <summary>
    /// The six corners of a hexagon around a center. A smaller size gives a shape inside a field
    /// (a border, an area), the order of the corners is the same.
    /// </summary>
    public static ImmutableArray<ScreenPoint> CornerPoints(ScreenPoint center, double size)
    {
        return [.. Enumerable.Range(0, 6).Select(corner => center.Polar(60 * corner - 30, size))];
    }

    /// <summary>
    /// The edge a hexagon shares with a neighbor: its two corners, in the order of <see cref="CornerPoints(Hexagon, double)"/>.
    /// </summary>
    public static (ScreenPoint From, ScreenPoint To) Edge(Hexagon hexagon, Hexagon neighbor, double size)
    {
        int direction = Hexagon.Directions.IndexOf(new Hexagon((short)(neighbor.X - hexagon.X), (short)(neighbor.Y - hexagon.Y)));
        if (direction < 0)
        {
            throw new ArgumentException($"{neighbor} is no neighbor of {hexagon}.", nameof(neighbor));
        }

        // The directions turn counterclockwise on the screen and start to the right, the corners turn
        // clockwise and start upper right: the edge to the right lies between the corners 0 and 1.
        ImmutableArray<ScreenPoint> corners = CornerPoints(hexagon, size);
        return (corners[(6 - direction) % 6], corners[(7 - direction) % 6]);
    }
}
