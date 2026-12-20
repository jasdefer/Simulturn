using System.Collections.Immutable;
using System.Globalization;
using Simulturn.Core.Rules.Model;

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
    /// The six corners of a hexagon as the <c>points</c> of an SVG polygon.
    /// </summary>
    public static string Corners(Hexagon hexagon, double size)
    {
        IEnumerable<string> corners = CornerPoints(hexagon, size)
            .Select(corner => string.Create(CultureInfo.InvariantCulture, $"{Rounded(corner.X):0.##},{Rounded(corner.Y):0.##}"));
        return string.Join(' ', corners);
    }

    // Adding zero turns a negative zero into zero, which would be written as "-0".
    private static double Rounded(double value) => Math.Round(value, 2) + 0.0;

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
