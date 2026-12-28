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

    // A remembered field, in parts of the size: its hatching, and its number that moves up to make room for the age.
    private const double HatchingShare = 0.8;
    private const double HatchingSpacing = 0.17;
    private const double NumberRise = 0.07;
    private const double AgeDrop = 0.36;
    private const int AgeTextSize = 10;

    // The dice of a field, one layer per thing drawn: the six edges of the grid take the layers 0 to 5.
    private const int AreaLayer = 6;
    private const int BorderLayer = 7;
    private const int MarkerLayer = 8;
    private const int ChoiceLayer = 9;
    private const int HatchingLayer = 10;

    /// <summary>
    /// The size of a number of a field.
    /// </summary>
    public static int TextSize(NumberWeight weight) => weight switch
    {
        NumberWeight.Strong => 22,
        NumberWeight.Quiet => 18,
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
            Number = field.Center is { } number
                ? Number(field.Hexagon, number, field.Age is null ? center : new ScreenPoint(center.X, center.Y - Size * NumberRise))
                : null,
            Memory = field.Age is { } age
                ? new DrawnMemory(
                    Sketch.Hatching(center, Size * HatchingShare, Size * HatchingSpacing, SketchRandom.Of(field.Hexagon, HatchingLayer)),
                    field.Area ?? Pen.Ink,
                    string.Create(CultureInfo.InvariantCulture, $"t−{age}"),
                    new ScreenPoint(center.X, center.Y + Size * AgeDrop),
                    AgeTextSize)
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

    private static DrawnNumber Number(Hexagon hexagon, FieldNumber number, ScreenPoint center)
    {
        int size = TextSize(number.Weight);
        return new DrawnNumber(
            number.Text,
            number.Pen,
            center,
            size,
            number.Marker is { } marker ? new DrawnMarker(Highlight(hexagon, number.Text, center, size), marker) : null);
    }

    // A highlighter marks the number, as a highlighter marks a word.
    private static string Highlight(Hexagon hexagon, string text, ScreenPoint center, int textSize) => Sketch.Highlight(
        center,
        text.Length * textSize * DigitWidth + textSize * HighlightOverhang,
        textSize * HighlightHeight,
        SketchRandom.Of(hexagon, MarkerLayer));
}

/// <summary>
/// One field as it is drawn, channel by channel. A channel the field does not show is null.
/// </summary>
public sealed record DrawnField(ScreenPoint Center)
{
    public DrawnArea? Area { get; init; }
    public DrawnBorder? Border { get; init; }
    public DrawnNumber? Number { get; init; }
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
/// The number of a field with its pen, its center and size, and the highlighter behind it if it has one.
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
