using System.Collections.Immutable;
using System.Globalization;
using Simulturn.Core.Rules.Model;
using Simulturn.Web.Client.Drawing;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.Map;

/// <summary>
/// How the channels of a field are drawn: the paths and sizes of every channel, in the units of
/// the drawing. The map and the samples of /style both draw a field through it, so a sample looks
/// like the field on the map.
/// </summary>
public static class FieldDrawing
{
    /// <summary>
    /// The size of a field: the distance from its center to a corner.
    /// </summary>
    public const double Size = 46;

    // The wash stays inside the grid, the border is drawn inward of it: both in parts of the size.
    private const double AreaShare = 0.93;
    private const double BorderShare = 0.8;

    private const double Margin = 4;

    // The highlighter of a number, in parts of its text size: the digits of --numbers have one width.
    private const double DigitWidth = 0.6;
    private const double HighlightOverhang = 0.8;
    private const double HighlightHeight = 1.05;

    // The bar, in parts of the size: it frames the number in the center. Its line and the least filling still seen, in units.
    private const double BarLength = 1.2;
    private const double BarHeight = 0.57;
    private const double BarLineWidth = 1.2;
    private const double BarLeastFilling = 3;

    // The hatching of a remembered field, in parts of the size.
    private const double HatchingShare = 0.8;
    private const double HatchingSpacing = 0.17;

    // The foot, a second number or the age, in parts of the size: the number above it moves up. In a ring the two are closer.
    private const double NumberRise = 0.07;
    private const double NumberRiseInRing = 0.1;
    private const double FootDrop = 0.36;
    private const double FootDropInRing = 0.22;
    private const int FootTextSize = 10;

    // The ring, in parts of the size. It stays inside the border and its signs stand on its line, in a gap as long as the
    // least a part takes. The gaps are given in degrees.
    private const double RingWidth = 0.07;
    private const double RingSignSize = 0.24;
    private const double RingDotSize = 0.29;
    private const double RingSignGap = RingLayout.LeastDegrees;
    private const double RingPartGap = 8;
    private const double RingShortest = 3;

    // An arrow between two fields, in parts of the size: its corners, from its middle along the way and to the
    // right of it, and where its number stands. It lies on the edge between the fields, and on the one of the
    // chosen field, which is lifted and larger, further out.
    private static readonly ImmutableArray<(double Along, double Aside)> _arrowCorners =
        [(-0.44, -0.136), (0.06, -0.17), (0.06, -0.32), (0.42, 0), (0.06, 0.32), (0.06, 0.17), (-0.44, 0.136)];
    private const double ArrowNumber = -0.09;
    private const double ArrowLifted = 1.24;
    private const double ArrowOutline = 1.6;
    private const double ArrowWobble = Sketch.Wobble * 0.35;
    private const int ArrowTextSize = 13;
    private const int ArrowLongTextSize = 10;

    // How far to its right a thing lies that shares the edge with another one coming the other way.
    private const double SharedEdge = 0.31;

    // A tip on the edge of the chosen field, in parts of the size: where its base and its point lie, half its base, and its key.
    private const double TipBase = 1.065;
    private const double TipPoint = 1.48;
    private const double TipHalfWidth = 0.283;
    private const double TipKey = 1.21;
    private const int TipTextSize = 11;

    /// <summary>
    /// How much larger the chosen field is drawn, as in style.css (.field-raised).
    /// </summary>
    private const double Raised = 1.16;

    // Small things shake less, or they lose their shape.
    private const double SmallWobble = Sketch.Wobble / 2;

    // The dice of a field, one layer per thing drawn: the six edges of the grid take the layers 0 to 5.
    private const int AreaLayer = 6;
    private const int BorderLayer = 7;
    private const int MarkerLayer = 8;
    private const int ChoiceLayer = 9;
    private const int HatchingLayer = 10;
    private const int RingLayer = 11;
    private const int FootMarkerLayer = 12;
    private const int BarLayer = 13;
    private const int DestinationLayer = 14;
    private const int ArrowLayers = 15;

    /// <summary>
    /// The distance of the ring from the center of its field.
    /// </summary>
    public const double RingRadius = Size * 0.52;

    /// <summary>
    /// The size of the number in the center of a field. A ring around it leaves it less room.
    /// </summary>
    public static int TextSize(NumberWeight weight, bool inRing = false) => weight switch
    {
        NumberWeight.Strong => inRing ? 20 : 22,
        NumberWeight.Quiet => inRing ? 12 : 18,
        _ => throw new ArgumentOutOfRangeException(nameof(weight), weight, "Unknown weight.")
    };

    /// <summary>
    /// The width of a border. Pencil is drawn twice and thinner (<see cref="Stroke"/>), so it starts wider.
    /// </summary>
    public static double BorderWidth(LineKind kind) => kind == LineKind.Pencil ? 3.3 : 2.5;

    /// <summary>
    /// The field where it lies on the map.
    /// </summary>
    public static DrawnField Of(FieldChannels field)
    {
        return Of(field, HexLayout.Center(field.Hexagon, Size));
    }

    /// <summary>
    /// The field around a center of its own, for a field that is drawn on no map. The lines shake by
    /// the dice of its hexagon all the same.
    /// </summary>
    public static DrawnField Of(FieldChannels field, ScreenPoint center)
    {
        bool inRing = field.Ring is not null;
        bool hasFoot = field.Foot is not null || field.Age is not null;
        ScreenPoint middle = hasFoot ? new ScreenPoint(center.X, center.Y - Size * (inRing ? NumberRiseInRing : NumberRise)) : center;
        ScreenPoint foot = new(center.X, center.Y + Size * (inRing ? FootDropInRing : FootDrop));

        // The hatching stands in for the wash: what is remembered is not filled.
        return new DrawnField(center)
        {
            Area = field.Area is { } pen && field.Age is null
                ? new DrawnArea(Sketch.Area(HexLayout.CornerPoints(center, Size * AreaShare), SketchRandom.Of(field.Hexagon, AreaLayer)), pen)
                : null,
            Border = field.Border is { } border
                ? new DrawnBorder(
                    Sketch.Outline(HexLayout.CornerPoints(center, Size * BorderShare), SketchRandom.Of(field.Hexagon, BorderLayer)),
                    border.Pen,
                    border.Kind,
                    BorderWidth(border.Kind))
                : null,
            Ring = field.Ring is { } ring
                ? Ring(ring, center, SketchRandom.Of(field.Hexagon, RingLayer))
                : null,
            Bar = field.Bar is { } bar
                ? Bar(bar, middle, SketchRandom.Of(field.Hexagon, BarLayer))
                : null,
            Number = field.Center is { } number
                ? Center(number, middle, TextSize(number.Weight, inRing), SketchRandom.Of(field.Hexagon, MarkerLayer))
                : null,
            Foot = field.Foot is { } second && field.Age is null
                ? Foot(second, foot, SketchRandom.Of(field.Hexagon, FootMarkerLayer))
                : null,
            Memory = field.Age is { } age
                ? new DrawnMemory(
                    Sketch.Hatching(center, Size * HatchingShare, Size * HatchingSpacing, SketchRandom.Of(field.Hexagon, HatchingLayer)),
                    field.Area ?? Pen.Ink,
                    string.Create(CultureInfo.InvariantCulture, $"t−{age}"),
                    foot,
                    FootTextSize)
                : null
        };
    }

    /// <summary>
    /// The grid of the fields as one shared line: an edge between two fields is drawn by the smaller one.
    /// </summary>
    public static ImmutableArray<string> Grid(IReadOnlySet<Hexagon> hexagons)
    {
        return [.. hexagons.Order().SelectMany(hexagon => Edges(hexagon, hexagons))];
    }

    /// <summary>
    /// The grid line around one field that is drawn on no map.
    /// </summary>
    public static string Outline(ScreenPoint center, SketchRandom random)
    {
        return Sketch.Outline(HexLayout.CornerPoints(center, Size), random);
    }

    /// <summary>
    /// The whole field as a closed shape, straight and without a shake: what is clicked, and the paper
    /// of a lifted field.
    /// </summary>
    public static string Shape(ScreenPoint center)
    {
        return ClosedShape(HexLayout.CornerPoints(center, Size));
    }

    /// <summary>
    /// The outline of the chosen field, on the line of the grid.
    /// </summary>
    public static string Choice(Hexagon hexagon, ScreenPoint center)
    {
        return Outline(center, SketchRandom.Of(hexagon, ChoiceLayer));
    }

    /// <summary>
    /// The outline of a field that something pulled over the map can be dropped on, just inside of it.
    /// </summary>
    public static string Destination(Hexagon hexagon, ScreenPoint center)
    {
        return Sketch.Outline(HexLayout.CornerPoints(center, Size * 0.9), SketchRandom.Of(hexagon, DestinationLayer), Sketch.Wobble * 0.8);
    }

    /// <summary>
    /// An arrow from one field to another with the number of its units in it.
    /// </summary>
    /// <param name="chosen">The chosen field, if there is one: on its edge the arrow lies further out.</param>
    /// <param name="sharesEdge">Whether something lies on the edge that leads the other way: the arrow keeps to its right then.</param>
    public static DrawnArrow Of(FieldArrow arrow, Hexagon? chosen, bool sharesEdge)
    {
        Way way = new(arrow.From, arrow.To);
        double along = arrow.From == chosen ? Size * ArrowLifted : arrow.To == chosen ? way.Length - Size * ArrowLifted : way.Length / 2;
        double degrees = HexLayout.Degrees(arrow.From, arrow.To);
        ScreenPoint origin = new(0, 0);
        ImmutableArray<ScreenPoint> corners = ArrowCorners(origin, degrees, Size);
        // The direction is part of the dice: two arrows of a field are two drawings.
        SketchRandom random = SketchRandom.Of(arrow.From, ArrowLayers + (int)Math.Round(degrees));
        string count = arrow.Count.ToString(CultureInfo.InvariantCulture);
        return new DrawnArrow(
            way.At(along, sharesEdge ? Size * SharedEdge : 0),
            ClosedShape(corners),
            Sketch.Outline(corners, random, ArrowWobble),
            ArrowOutline,
            $"M{Sketch.Point(origin.Polar(degrees, Size * _arrowCorners[0].Along))}L{Sketch.Point(origin.Polar(degrees, Size * _arrowCorners[3].Along))}",
            origin.Polar(degrees, Size * ArrowNumber),
            count,
            count.Length > 2 ? ArrowLongTextSize : ArrowTextSize);
    }

    /// <summary>
    /// The shape of an arrow alone, for a small one outside the map.
    /// </summary>
    /// <param name="degrees">Where it points, as <see cref="HexLayout.Degrees"/> gives it.</param>
    public static string ArrowShape(ScreenPoint middle, double degrees, double size) => ClosedShape(ArrowCorners(middle, degrees, size));

    /// <summary>
    /// The tip on the edge of the chosen field that points to a neighbor.
    /// </summary>
    /// <param name="sharesEdge">Whether an arrow comes from there: the tip keeps to its right then, as the arrow does.</param>
    public static DrawnTip Tip(Hexagon chosen, Hexagon neighbor, bool sharesEdge = false)
    {
        double degrees = HexLayout.Degrees(chosen, neighbor);
        ScreenPoint origin = new(0, 0);
        // The edge of a field is closer to its center than its corners.
        double risen = Size * (Raised - 1) * Math.Cos(Math.PI / 6);
        return new DrawnTip(
            new Way(chosen, neighbor).At(Size * TipBase, sharesEdge ? Size * SharedEdge : 0),
            origin.Polar(degrees + 180, risen),
            ClosedShape([origin.Polar(degrees + 90, Size * TipHalfWidth), origin.Polar(degrees, Size * (TipPoint - TipBase)), origin.Polar(degrees - 90, Size * TipHalfWidth)]),
            origin.Polar(degrees, Size * (TipKey - TipBase)),
            TipTextSize);
    }

    /// <summary>
    /// Where the signs of the ring are that can be pulled off the chosen field: the units that stand there.
    /// </summary>
    public static ImmutableArray<RingGrip> Grips(FieldChannels chosen)
    {
        ScreenPoint center = HexLayout.Center(chosen.Hexagon, Size);
        return chosen.Ring is not { } ring
            ? []
            : [.. RingLayout.Of(ring.Parts)
                .Where(span => span.Part.Kind == LineKind.Solid)
                .Select(span => new RingGrip(span.Part.Unit, center.Polar(span.Middle, RingRadius * Raised), Size * RingSignSize * Raised))];
    }

    /// <summary>
    /// The <c>viewBox</c> of an SVG that holds the fields with a small margin.
    /// </summary>
    public static string ViewBox(IReadOnlyCollection<Hexagon> hexagons)
    {
        if (hexagons.Count == 0)
        {
            return "0 0 0 0";
        }
        List<ScreenPoint> centers = [.. hexagons.Select(hexagon => HexLayout.Center(hexagon, Size))];
        double reach = Size + Margin;
        double left = centers.Min(center => center.X) - reach;
        double top = centers.Min(center => center.Y) - reach;
        double width = centers.Max(center => center.X) + reach - left;
        double height = centers.Max(center => center.Y) + reach - top;
        return $"{Sketch.Number(left)} {Sketch.Number(top)} {Sketch.Number(width)} {Sketch.Number(height)}";
    }

    private static IEnumerable<string> Edges(Hexagon hexagon, IReadOnlySet<Hexagon> hexagons)
    {
        for (int direction = 0; direction < Hexagon.Directions.Length; direction++)
        {
            Hexagon neighbor = hexagon + Hexagon.Directions[direction];
            if (hexagons.Contains(neighbor) && neighbor.CompareTo(hexagon) < 0)
            {
                continue;
            }
            (ScreenPoint from, ScreenPoint to) = HexLayout.Edge(hexagon, neighbor, Size);
            yield return Sketch.Line(from, to, SketchRandom.Of(hexagon, direction));
        }
    }

    private static DrawnNumber Center(FieldNumber number, ScreenPoint center, int size, SketchRandom random)
    {
        return new DrawnNumber(
            number.Text,
            number.Pen,
            center,
            size,
            number.Marker is { } marker ? new DrawnMarker(Highlight(number.Text, center, size, random, Sketch.Wobble), marker) : null,
            number.Leaving);
    }

    private static DrawnNumber Foot(FootNumber number, ScreenPoint center, SketchRandom random)
    {
        return new DrawnNumber(
            number.Text,
            number.Pen,
            center,
            FootTextSize,
            number.Marker is { } marker ? new DrawnMarker(Highlight(number.Text, center, FootTextSize, random, SmallWobble), marker) : null);
    }

    // A highlighter marks the number, as a highlighter marks a word.
    private static string Highlight(string text, ScreenPoint center, int textSize, SketchRandom random, double wobble)
    {
        double length = text.Length * textSize * DigitWidth + textSize * HighlightOverhang;
        return Sketch.Highlight(center, length, textSize * HighlightHeight, random, wobble);
    }

    private static DrawnBar Bar(FieldBar bar, ScreenPoint center, SketchRandom random)
    {
        double full = Size * BarLength;
        string outline = Sketch.Outline(Box(full), random, SmallWobble);
        return new DrawnBar(
            outline,
            BarLineWidth,
            bar.Share > 0 ? new DrawnMarker(Sketch.Area(Box(Math.Max(BarLeastFilling, full * bar.Share)), random, SmallWobble), bar.Marker) : null);

        // From the left end of the bar on.
        ScreenPoint[] Box(double length)
        {
            double left = center.X - full / 2;
            double top = center.Y - Size * BarHeight / 2;
            double bottom = center.Y + Size * BarHeight / 2;
            return [new(left, top), new(left + length, top), new(left + length, bottom), new(left, bottom)];
        }
    }

    private static DrawnRing Ring(FieldRing ring, ScreenPoint center, SketchRandom random)
    {
        return new DrawnRing(ring.Pen, Size * RingWidth, [.. RingLayout.Of(ring.Parts).Select(span => RingPart(span, center, random))], ring.Remembered);
    }

    private static DrawnRingPart RingPart(RingSpan span, ScreenPoint center, SketchRandom random)
    {
        double size = Size * (span.Part.Unit == Unit.Dot ? RingDotSize : RingSignSize);
        string line = RingLine(center, span.From + RingPartGap / 2, span.Middle - RingSignGap / 2, random)
            + RingLine(center, span.Middle + RingSignGap / 2, span.To - RingPartGap / 2, random);
        return new DrawnRingPart(span.Part.Unit, line, SignPaths.Of(span.Part.Unit, center.Polar(span.Middle, RingRadius), size), span.Part.Kind, span.Part.Leaving);
    }

    // The smallest parts have no room for a line beside their sign.
    private static string RingLine(ScreenPoint center, double from, double to, SketchRandom random)
    {
        return to - from < RingShortest ? "" : Sketch.Arc(center, RingRadius, from, to, random, SmallWobble);
    }

    private static string ClosedShape(ImmutableArray<ScreenPoint> corners) => "M" + string.Join('L', corners.Select(Sketch.Point)) + "Z";

    private static ImmutableArray<ScreenPoint> ArrowCorners(ScreenPoint middle, double degrees, double size)
    {
        return [.. _arrowCorners.Select(corner => middle.Polar(degrees, size * corner.Along).Polar(degrees + 90, size * corner.Aside))];
    }

    // The line from the center of one field to the center of another.
    private readonly struct Way
    {
        private readonly ScreenPoint _start;
        private readonly double _alongX;
        private readonly double _alongY;

        public Way(Hexagon from, Hexagon to)
        {
            _start = HexLayout.Center(from, Size);
            ScreenPoint end = HexLayout.Center(to, Size);
            Length = _start.DistanceTo(end);
            _alongX = (end.X - _start.X) / Length;
            _alongY = (end.Y - _start.Y) / Length;
        }

        public double Length { get; }

        // So far along the way and so far to the right of it.
        public ScreenPoint At(double along, double aside)
        {
            return new ScreenPoint(_start.X + _alongX * along - _alongY * aside, _start.Y + _alongY * along + _alongX * aside);
        }
    }
}

/// <summary>
/// One field as it is drawn, channel by channel. A channel the field does not show is null.
/// </summary>
public sealed record DrawnField(ScreenPoint Center)
{
    public DrawnArea? Area { get; init; }
    public DrawnBorder? Border { get; init; }
    public DrawnRing? Ring { get; init; }
    public DrawnBar? Bar { get; init; }
    public DrawnNumber? Number { get; init; }
    public DrawnNumber? Foot { get; init; }
    public DrawnMemory? Memory { get; init; }
}

/// <summary>
/// The wash of a field: the <c>d</c> of its shape and the pen that fills it.
/// </summary>
public readonly record struct DrawnArea(string Path, Pen Pen);

/// <summary>
/// The border of a field: the <c>d</c> of its line, its pen, its kind and its width.
/// </summary>
public readonly record struct DrawnBorder(string Path, Pen Pen, LineKind Kind, double Width);

/// <summary>
/// The ring of a field: its pen, the width of its line, its parts and whether it is remembered.
/// </summary>
public sealed record DrawnRing(Pen Pen, double Width, ImmutableArray<DrawnRingPart> Parts, bool Remembered);

/// <summary>
/// One part of a ring: its type, the <c>d</c> of its line, empty where only its sign has room, the
/// <c>d</c> of the sign of its type, its kind, and whether some of it leave.
/// </summary>
public readonly record struct DrawnRingPart(Unit Unit, string Line, string Sign, LineKind Kind, bool Leaving);

/// <summary>
/// The bar of a field: the <c>d</c> of its outline, the width of that line, and the highlighter that
/// fills it, null where nothing is left.
/// </summary>
public readonly record struct DrawnBar(string Outline, double Width, DrawnMarker? Filling);

/// <summary>
/// A number of a field with its pen, its center and size, the highlighter behind it if it has one, and
/// whether everybody it counts leaves.
/// </summary>
public readonly record struct DrawnNumber(string Text, Pen Pen, ScreenPoint Center, int Size, DrawnMarker? Marker, bool Leaving = false);

/// <summary>
/// What marks a field as remembered: the <c>d</c> of its hatching with the pen of whoever is
/// remembered there, and its age as a number with its center and size.
/// </summary>
public readonly record struct DrawnMemory(string Path, Pen Pen, string Age, ScreenPoint AgeCenter, int AgeSize);

/// <summary>
/// An arrow between two fields: where its middle lies and, drawn around it, the <c>d</c> of its shape,
/// its outline with its width, the one line a pen as broad as the arrow draws it with, and the number
/// in it with its center and size. So an arrow that lies somewhere else is the same drawing, moved.
/// </summary>
public readonly record struct DrawnArrow(ScreenPoint Middle, string Shape, string Outline, double OutlineWidth, string PenLine, ScreenPoint CountCenter, string Count, int CountSize);

/// <summary>
/// A tip on the edge of the chosen field: where it stands on the edge and, drawn around that, where
/// the edge is while the field still lies on the map, the <c>d</c> of its shape, and the center and
/// size of its key.
/// </summary>
public readonly record struct DrawnTip(ScreenPoint Base, ScreenPoint Start, string Path, ScreenPoint KeyCenter, int KeySize);

/// <summary>
/// The sign of a type on the ring of the chosen field, as the circle that is grabbed to pull it.
/// </summary>
public readonly record struct RingGrip(Unit Unit, ScreenPoint Center, double Radius);

/// <summary>
/// What a highlighter fills: the <c>d</c> of the shape and which highlighter it is.
/// </summary>
public readonly record struct DrawnMarker(string Path, Marker Kind);
