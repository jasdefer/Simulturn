using System.Globalization;
using Simulturn.Core.Rules.Model;

namespace Simulturn.Web.Client.Map;

/// <summary>
/// Where a hexagon lies on the screen: pointy tops, the x axis to the right, the y axis down right.
/// </summary>
public static class HexLayout
{
    private static readonly double _sqrt3 = Math.Sqrt(3);

    public static (double X, double Y) Center(Hexagon hexagon, double size)
    {
        return (size * _sqrt3 * (hexagon.X + hexagon.Y / 2.0), size * 1.5 * hexagon.Y);
    }

    /// <summary>
    /// The six corners of a hexagon as the <c>points</c> of an SVG polygon.
    /// </summary>
    public static string Corners(Hexagon hexagon, double size)
    {
        (double x, double y) = Center(hexagon, size);
        IEnumerable<string> corners = Enumerable.Range(0, 6).Select(corner =>
        {
            double angle = Math.PI / 3 * corner - Math.PI / 6;
            return string.Create(CultureInfo.InvariantCulture, $"{x + size * Math.Cos(angle):0.##},{y + size * Math.Sin(angle):0.##}");
        });
        return string.Join(' ', corners);
    }
}
