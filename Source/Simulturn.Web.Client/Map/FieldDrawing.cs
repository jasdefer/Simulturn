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

    // The stroke that tells a share, in parts of the size: its full length, and in units the least that is still seen.
    private const double FullStroke = 1.2;
    private const double LeastStroke = 5;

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
        return "M" + string.Join('L', HexLayout.CornerPoints(center, Size).Select(Sketch.Point)) + "Z";
    }

    /// <summary>
    /// The outline of the chosen field, on the line of the grid.
    /// </summary>
    public static string Choice(Hexagon hexagon, ScreenPoint center)
    {
        return Outline(center, SketchRandom.Of(hexagon, ChoiceLayer));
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
        string Stroke() => number.MarkedShare is { } share
            ? ShareStroke(share, center, size, random)
            : Highlight(number.Text, center, size, random, Sketch.Wobble);

        return new DrawnNumber(number.Text, number.Pen, center, size, number.Marker is { } marker ? new DrawnMarker(Stroke(), marker) : null);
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

    // The stroke that tells a share starts where the full one would.
    private static string ShareStroke(double share, ScreenPoint center, int textSize, SketchRandom random)
    {
        double full = Size * FullStroke;
        double length = Math.Max(LeastStroke, full * share);
        return Sketch.Highlight(new ScreenPoint(center.X - (full - length) / 2, center.Y), length, textSize * HighlightHeight, random);
    }

    private static DrawnRing Ring(FieldRing ring, ScreenPoint center, SketchRandom random)
    {
        return new DrawnRing(ring.Pen, Size * RingWidth, [.. RingLayout.Of(ring.Parts).Select(span => RingPart(span, center, random))]);
    }

    private static DrawnRingPart RingPart(RingSpan span, ScreenPoint center, SketchRandom random)
    {
        double size = Size * (span.Part.Unit == Unit.Dot ? RingDotSize : RingSignSize);
        string line = RingLine(center, span.From + RingPartGap / 2, span.Middle - RingSignGap / 2, random)
            + RingLine(center, span.Middle + RingSignGap / 2, span.To - RingPartGap / 2, random);
        return new DrawnRingPart(line, SignPaths.Of(span.Part.Unit, center.Polar(span.Middle, RingRadius), size), span.Part.Kind);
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
/// The ring of a field: its pen, the width of its line and its parts.
/// </summary>
public sealed record DrawnRing(Pen Pen, double Width, ImmutableArray<DrawnRingPart> Parts);

/// <summary>
/// One part of a ring: the <c>d</c> of its line, empty where only its sign has room, the <c>d</c> of
/// the sign of its type, and its kind.
/// </summary>
public readonly record struct DrawnRingPart(string Line, string Sign, LineKind Kind);

/// <summary>
/// A number of a field with its pen, its center and size, and the highlighter behind it if it has one.
/// </summary>
public readonly record struct DrawnNumber(string Text, Pen Pen, ScreenPoint Center, int Size, DrawnMarker? Marker);

/// <summary>
/// What marks a field as remembered: the <c>d</c> of its hatching with the pen of whoever is
/// remembered there, and its age as a number with its center and size.
/// </summary>
public readonly record struct DrawnMemory(string Path, Pen Pen, string Age, ScreenPoint AgeCenter, int AgeSize);

/// <summary>
/// The stroke of a highlighter: the <c>d</c> of its shape and which highlighter it is.
/// </summary>
public readonly record struct DrawnMarker(string Path, Marker Kind);
