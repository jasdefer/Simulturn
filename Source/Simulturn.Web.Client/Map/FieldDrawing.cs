using System.Collections.Immutable;
using Simulturn.Core.Rules.Model;
using Simulturn.Web.Client.Drawing;
using Simulturn.Web.Client.Sheets;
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

    // The hatching of a field that is not fully seen, in parts of the size: it fills the field to its edges. Half in sight
    // it has half the lines.
    private const double HatchingShare = 0.86;
    private const double HatchingSpacing = 0.17;
    private const double HatchingSpacingInHalfSight = 2 * HatchingSpacing;
    private const double HatchingWobble = 1.6;

    // The foot, in parts of the size: the number above it moves up. In a ring the two are closer.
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

    /// <summary>
    /// How much larger the chosen field is drawn. The stylesheet gets it from <see cref="LiftedField"/>, and
    /// whatever lies on the edge of the field is placed by it.
    /// </summary>
    public const double Raised = 1.16;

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
    private const int CrossHatchingLayer = 15;

    /// <summary>
    /// How many layers of the dice of a hexagon its field takes. What else is drawn with them starts there.
    /// </summary>
    public const int Layers = 16;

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
        ScreenPoint middle = field.Foot is not null ? new ScreenPoint(center.X, center.Y - Size * (inRing ? NumberRiseInRing : NumberRise)) : center;
        ScreenPoint foot = new(center.X, center.Y + Size * (inRing ? FootDropInRing : FootDrop));

        return new DrawnField(center)
        {
            Area = field.Area is { } pen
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
            Foot = field.Foot is { } second
                ? Foot(second, foot, SketchRandom.Of(field.Hexagon, FootMarkerLayer))
                : null,
            Hatching = Hatching(field.Sight, field.Hexagon, center)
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
        return Sketch.Shape(HexLayout.CornerPoints(center, Size));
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

    // The less is seen, the denser the pencil: a few lines, many, many both ways.
    private static DrawnHatching? Hatching(SightLevel sight, Hexagon hexagon, ScreenPoint center)
    {
        return sight switch
        {
            SightLevel.Full => null,
            SightLevel.Half => new DrawnHatching(Lines(HatchingSpacingInHalfSight, HatchingLayer), IsLight: true),
            SightLevel.Before => new DrawnHatching(Lines(HatchingSpacing, HatchingLayer)),
            SightLevel.Never => new DrawnHatching(Lines(HatchingSpacing, HatchingLayer) + Lines(HatchingSpacing, CrossHatchingLayer, falling: true)),
            _ => throw new ArgumentOutOfRangeException(nameof(sight), sight, "Unknown level.")
        };

        string Lines(double spacing, int layer, bool falling = false)
        {
            return Sketch.Hatching(center, Size * HatchingShare, Size * spacing, SketchRandom.Of(hexagon, layer), HatchingWobble, falling);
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
    public DrawnHatching? Hatching { get; init; }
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
/// What says how much of a field is seen: the <c>d</c> of its hatching in pencil, and whether it is the
/// light one of a field half in sight.
/// </summary>
public readonly record struct DrawnHatching(string Path, bool IsLight = false);

/// <summary>
/// The sign of a type on the ring of the chosen field, as the circle that is grabbed to pull it.
/// </summary>
public readonly record struct RingGrip(Unit Unit, ScreenPoint Center, double Radius);

/// <summary>
/// What a highlighter fills: the <c>d</c> of the shape and which highlighter it is.
/// </summary>
public readonly record struct DrawnMarker(string Path, Marker Kind);
