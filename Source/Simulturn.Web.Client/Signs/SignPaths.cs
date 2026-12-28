using Simulturn.Core.Rules.Model;
using Simulturn.Web.Client.Drawing;

namespace Simulturn.Web.Client.Signs;

/// <summary>
/// The shapes of the legend as the <c>d</c> of an SVG path, around a center and in a box of the
/// given size. A shape tells the type and nothing else: a unit is flat and filled (hollow while it is
/// in training), a building a solid drawn as an outline that is told by its outline alone.
/// </summary>
public static class SignPaths
{
    public static string Of(Unit unit, ScreenPoint center, double size)
    {
        (double x, double y) = center;
        return unit switch
        {
            Unit.Dot => Circle(center, size * 0.2),
            Unit.Triangle => $"M{N(x)} {N(y - size * 0.45)}L{N(x + size * 0.45)} {N(y + size * 0.35)}L{N(x - size * 0.45)} {N(y + size * 0.35)}Z",
            Unit.Circle => Circle(center, size * 0.38),
            Unit.Square => $"M{N(x - size * 0.35)} {N(y - size * 0.35)}h{N(size * 0.7)}v{N(size * 0.7)}h{N(-size * 0.7)}Z",
            _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, "Unknown unit.")
        };
    }

    public static string Of(Building building, ScreenPoint center, double size)
    {
        (double x, double y) = center;
        return building switch
        {
            Building.Plane =>
                $"M{N(x - size * 0.5)} {N(y + size * 0.22)}L{N(x - size * 0.2)} {N(y - size * 0.22)}L{N(x + size * 0.5)} {N(y - size * 0.22)}L{N(x + size * 0.2)} {N(y + size * 0.22)}Z"
                + $"M{N(x - size * 0.35)} {N(y)}H{N(x + size * 0.35)}M{N(x + size * 0.15)} {N(y - size * 0.22)}L{N(x - size * 0.15)} {N(y + size * 0.22)}",
            Building.Axis =>
                $"M{N(x - size * 0.1)} {N(y + size * 0.15)}V{N(y - size * 0.45)}M{N(x - size * 0.1)} {N(y + size * 0.15)}H{N(x + size * 0.45)}"
                + $"M{N(x - size * 0.1)} {N(y + size * 0.15)}L{N(x - size * 0.42)} {N(y + size * 0.42)}",
            Building.Dome =>
                $"M{N(x - size * 0.45)} {N(y + size * 0.2)}A{N(size * 0.45)} {N(size * 0.45)} 0 0 1 {N(x + size * 0.45)} {N(y + size * 0.2)}"
                + $"A{N(size * 0.45)} {N(size * 0.14)} 0 0 1 {N(x - size * 0.45)} {N(y + size * 0.2)}"
                + $"A{N(size * 0.45)} {N(size * 0.14)} 0 0 1 {N(x + size * 0.45)} {N(y + size * 0.2)}",
            Building.Pyramid =>
                $"M{N(x)} {N(y - size * 0.45)}L{N(x + size * 0.45)} {N(y + size * 0.35)}L{N(x - size * 0.45)} {N(y + size * 0.35)}Z"
                + $"M{N(x)} {N(y - size * 0.45)}L{N(x + size * 0.1)} {N(y + size * 0.35)}",
            Building.Cube => Cube(x - size * 0.38, y - size * 0.12, size * 0.5, size * 0.18),
            _ => throw new ArgumentOutOfRangeException(nameof(building), building, "Unknown building.")
        };
    }

    /// <summary>
    /// The sign of a corner mark. A research shows the unit it acts on with an arrow up; without a
    /// unit only the arrow.
    /// </summary>
    public static string Of(CornerMark mark, ScreenPoint center, double size, Unit? researched = null)
    {
        (double x, double y) = center;
        double half = size * 0.35;
        return mark switch
        {
            CornerMark.Research => researched is Unit unit
                ? Of(unit, new ScreenPoint(x - size * 0.2, y + size * 0.05), size * 0.75) + ArrowUp(x + size * 0.32, y, size * 0.4)
                : ArrowUp(x, y, size * 0.4),
            CornerMark.Fight => $"M{N(x - half)} {N(y - half)}L{N(x + half)} {N(y + half)}M{N(x + half)} {N(y - half)}L{N(x - half)} {N(y + half)}",
            CornerMark.Cancelled => $"M{N(x - half)} {N(y + half * 0.25)}L{N(x + half)} {N(y - half * 0.25)}",
            CornerMark.Done => $"M{N(x - half)} {N(y)}L{N(x - half * 0.3)} {N(y + half * 0.7)}L{N(x + half)} {N(y - half * 0.8)}",
            _ => throw new ArgumentOutOfRangeException(nameof(mark), mark, "Unknown corner mark.")
        };
    }

    /// <summary>
    /// The place of a corner mark in a field of the given size: its center.
    /// </summary>
    public static ScreenPoint Place(CornerMark mark, ScreenPoint fieldCenter, double fieldSize)
    {
        double degrees = mark switch
        {
            CornerMark.Research => -60,
            CornerMark.Fight => -120,
            CornerMark.Cancelled => 120,
            CornerMark.Done => 60,
            _ => throw new ArgumentOutOfRangeException(nameof(mark), mark, "Unknown corner mark.")
        };
        return fieldCenter.Polar(degrees, fieldSize * 0.66);
    }

    /// <summary>
    /// A circle as a path, so that every sign is one path.
    /// </summary>
    public static string Circle(ScreenPoint center, double radius)
    {
        return $"M{N(center.X - radius)} {N(center.Y)}a{N(radius)} {N(radius)} 0 1 0 {N(2 * radius)} 0a{N(radius)} {N(radius)} 0 1 0 {N(-2 * radius)} 0";
    }

    private static string Cube(double left, double top, double side, double depth)
    {
        return $"M{N(left)} {N(top)}h{N(side)}v{N(side)}h{N(-side)}Z"
            + $"M{N(left)} {N(top)}l{N(depth)} {N(-depth)}h{N(side)}v{N(side)}l{N(-depth)} {N(depth)}"
            + $"M{N(left + side)} {N(top)}l{N(depth)} {N(-depth)}";
    }

    private static string ArrowUp(double x, double y, double half)
    {
        return $"M{N(x)} {N(y + half)}V{N(y - half)}M{N(x - half * 0.5)} {N(y - half * 0.4)}L{N(x)} {N(y - half)}L{N(x + half * 0.5)} {N(y - half * 0.4)}";
    }

    private static string N(double value) => Sketch.Number(value);
}
