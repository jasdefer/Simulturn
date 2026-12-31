using System.Globalization;
using System.Text;

namespace Simulturn.Web.Client.Drawing;

/// <summary>
/// The lines of a hand: every function gives the <c>d</c> of an SVG path. The shake comes from the
/// dice passed in and from nothing else, so the same dice draw the same line. No filter is involved.
/// </summary>
public static class Sketch
{
    /// <summary>
    /// How far a line strays, in the units of the drawing.
    /// </summary>
    public const double Wobble = 2.2;

    /// <summary>
    /// A line from one point to another: it starts and ends a little off and bends in the middle.
    /// </summary>
    public static string Line(ScreenPoint from, ScreenPoint to, SketchRandom random, double wobble = Wobble)
    {
        double length = from.DistanceTo(to);
        if (length == 0)
        {
            length = 1;
        }
        double alongX = (to.X - from.X) / length;
        double alongY = (to.Y - from.Y) / length;
        double acrossX = -alongY;
        double acrossY = alongX;
        double overshoot = wobble * 0.9;

        ScreenPoint start = Shift(from, alongX, alongY, -overshoot * random.Next(), acrossX, acrossY, random.Around(wobble));
        ScreenPoint end = Shift(to, alongX, alongY, overshoot * random.Next(), acrossX, acrossY, random.Around(wobble));
        ScreenPoint middle = new((from.X + to.X) / 2, (from.Y + to.Y) / 2);
        ScreenPoint bend = Shift(middle, alongX, alongY, 0, acrossX, acrossY, random.Around(wobble * 1.8));

        return $"M{Point(start)}Q{Point(bend)} {Point(end)}";
    }

    /// <summary>
    /// The closed outline of a shape, one line per side.
    /// </summary>
    public static string Outline(IReadOnlyList<ScreenPoint> corners, SketchRandom random, double wobble = Wobble)
    {
        StringBuilder path = new();
        for (int corner = 0; corner < corners.Count; corner++)
        {
            path.Append(Line(corners[corner], corners[(corner + 1) % corners.Count], random, wobble));
        }
        return path.ToString();
    }

    /// <summary>
    /// A shape to fill: the corners stray, the sides are straight.
    /// </summary>
    public static string Area(IReadOnlyList<ScreenPoint> corners, SketchRandom random, double wobble = Wobble * 2.5)
    {
        IEnumerable<string> points = corners
            .Select(corner => Point(new ScreenPoint(corner.X + random.Around(wobble), corner.Y + random.Around(wobble))));
        return "M" + string.Join('L', points) + "Z";
    }

    /// <summary>
    /// The closed shape with these corners, straight and without a shake: what is clicked, or filled
    /// beneath an outline that is drawn by hand.
    /// </summary>
    public static string Shape(IEnumerable<ScreenPoint> corners) => "M" + string.Join('L', corners.Select(Point)) + "Z";

    /// <summary>
    /// One stroke of a highlighter across a word, as a shape to fill: a band around the center, a
    /// little tilted and bent, its ends cut aslant like the tip of a highlighter.
    /// </summary>
    public static string Highlight(ScreenPoint center, double length, double height, SketchRandom random, double wobble = Wobble)
    {
        double slant = height * 0.4;
        double tilt = random.Around(wobble * 2);
        double left = center.X - length / 2 + random.Around(wobble);
        double right = center.X + length / 2 + random.Around(wobble);
        double leftY = center.Y - tilt / 2;
        double rightY = center.Y + tilt / 2;

        ScreenPoint topLeft = new(left + slant / 2, leftY - height / 2);
        ScreenPoint topRight = new(right + slant / 2, rightY - height / 2);
        ScreenPoint bottomRight = new(right - slant / 2, rightY + height / 2);
        ScreenPoint bottomLeft = new(left - slant / 2, leftY + height / 2);
        ScreenPoint topBend = new((topLeft.X + topRight.X) / 2, (topLeft.Y + topRight.Y) / 2 + random.Around(wobble));
        ScreenPoint bottomBend = new((bottomLeft.X + bottomRight.X) / 2, (bottomLeft.Y + bottomRight.Y) / 2 + random.Around(wobble));

        return $"M{Point(topLeft)}Q{Point(topBend)} {Point(topRight)}L{Point(bottomRight)}Q{Point(bottomBend)} {Point(bottomLeft)}Z";
    }

    /// <summary>
    /// Slanted lines that fill a circle, from lower left to upper right, or falling, from upper left to lower right.
    /// </summary>
    public static string Hatching(ScreenPoint center, double radius, double spacing, SketchRandom random, double wobble = Wobble, bool falling = false)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(spacing);
        double slant = Math.Sqrt(0.5);
        double across = falling ? -slant : slant;
        StringBuilder path = new();
        for (double offset = -radius * 0.9; offset <= radius * 0.9; offset += spacing)
        {
            double half = Math.Sqrt(radius * radius - offset * offset);
            ScreenPoint middle = new(center.X + across * offset, center.Y + slant * offset);
            ScreenPoint from = new(middle.X - across * half, middle.Y + slant * half);
            ScreenPoint to = new(middle.X + across * half, middle.Y - slant * half);
            path.Append(Line(from, to, random, wobble));
        }
        return path.ToString();
    }

    /// <summary>
    /// A part of a circle, clockwise on the screen from one angle to the other.
    /// </summary>
    public static string Arc(ScreenPoint center, double radius, double fromDegrees, double toDegrees, SketchRandom random, double wobble = Wobble)
    {
        int steps = Math.Max(2, (int)Math.Round((toDegrees - fromDegrees) / 8));
        IEnumerable<string> points = Enumerable.Range(0, steps + 1)
            .Select(step => center.Polar(fromDegrees + (toDegrees - fromDegrees) * step / steps, radius + random.Around(wobble * 0.8)))
            .Select(Point);
        return "M" + string.Join('L', points);
    }

    /// <summary>
    /// An arrow: a line and the two strokes of its head.
    /// </summary>
    public static string Arrow(ScreenPoint from, ScreenPoint to, double head, SketchRandom random, double wobble = Wobble)
    {
        double length = from.DistanceTo(to);
        if (length == 0)
        {
            return "";
        }
        double alongX = (to.X - from.X) / length;
        double alongY = (to.Y - from.Y) / length;
        ScreenPoint left = new(to.X - alongX * head - alongY * head * 0.6, to.Y - alongY * head + alongX * head * 0.6);
        ScreenPoint right = new(to.X - alongX * head + alongY * head * 0.6, to.Y - alongY * head - alongX * head * 0.6);
        return Line(from, to, random, wobble) + Line(to, left, random, wobble * 0.4) + Line(to, right, random, wobble * 0.4);
    }

    /// <summary>
    /// A number as it stands in a path: one decimal, a point as separator.
    /// </summary>
    public static string Number(double value) => (Math.Round(value, 1) + 0.0).ToString("0.#", CultureInfo.InvariantCulture);

    /// <summary>
    /// A point as it stands in a path.
    /// </summary>
    public static string Point(ScreenPoint point) => $"{Number(point.X)} {Number(point.Y)}";

    private static ScreenPoint Shift(ScreenPoint point, double alongX, double alongY, double along, double acrossX, double acrossY, double across)
    {
        return new ScreenPoint(point.X + alongX * along + acrossX * across, point.Y + alongY * along + acrossY * across);
    }
}
