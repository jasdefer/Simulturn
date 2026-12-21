using System.Collections.Immutable;
using Simulturn.Core.Rules.Model;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.Map;

/// <summary>
/// How the channels of a field are drawn: the paths, classes and sizes of every channel, in the
/// units of the drawing. The map and the samples of /style both draw a field through it, so a
/// sample looks like the field on the map.
/// </summary>
public static class FieldDrawing
{
    /// <summary>
    /// The size of a field: the distance from its center to a corner.
    /// </summary>
    public const double Size = 46;

    /// <summary>
    /// The wash of a field, in parts of its size: it stays inside the grid.
    /// </summary>
    public const double AreaShare = 0.93;

    /// <summary>
    /// The border of a field, in parts of its size: it is drawn inward of the grid.
    /// </summary>
    public const double BorderShare = 0.8;

    private const double Margin = 4;

    // The highlighter of a number, in parts of its text size: the digits of --numbers have one width.
    private const double DigitWidth = 0.6;
    private const double HighlightOverhang = 0.8;
    private const double HighlightHeight = 1.05;

    // The dice of a field, one layer per thing drawn: the six edges of the grid take the layers 0 to 5.
    private const int AreaLayer = 6;
    private const int BorderLayer = 7;
    private const int MarkerLayer = 8;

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
        int textSize = TextSize(field.Center?.Weight ?? NumberWeight.Strong);
        return new DrawnField(center)
        {
            Area = field.Area is null
                ? null
                : Sketch.Area(HexLayout.CornerPoints(center, Size * AreaShare), SketchRandom.Of(field.Hexagon, AreaLayer)),
            AreaClass = field.Area is { } pen ? $"wash {pen.CssClass}" : null,
            Marker = field.Center is { Marker: not null } number ? Highlight(field.Hexagon, number.Text, center, textSize) : null,
            MarkerClass = field.Center?.Marker is { } marker ? MarkerClass(marker) : null,
            Border = field.Border is null
                ? null
                : Sketch.Outline(HexLayout.CornerPoints(center, Size * BorderShare), SketchRandom.Of(field.Hexagon, BorderLayer)),
            BorderPen = field.Border?.Pen.CssClass,
            BorderKind = field.Border?.Kind ?? LineKind.Solid,
            BorderWidth = BorderWidth(field.Border?.Kind ?? LineKind.Solid),
            Text = field.Center?.Text,
            TextPen = field.Center?.Pen.CssClass,
            TextSize = textSize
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

    // A highlighter marks the number, as a highlighter marks a word.
    private static string Highlight(Hexagon hexagon, string text, ScreenPoint center, int textSize) => Sketch.Highlight(
        center,
        text.Length * textSize * DigitWidth + textSize * HighlightOverhang,
        textSize * HighlightHeight,
        SketchRandom.Of(hexagon, MarkerLayer));

    private static string MarkerClass(Marker marker) => marker switch
    {
        Marker.Matter => "marker-matter",
        Marker.Vision => "marker-vision",
        _ => throw new ArgumentOutOfRangeException(nameof(marker), marker, "Unknown marker.")
    };
}

/// <summary>
/// One field as it is drawn: the <c>d</c> of every path with its class, the number with its pen and
/// size. What the field does not show is null.
/// </summary>
public sealed record DrawnField(ScreenPoint Center)
{
    public string? Area { get; init; }
    public string? AreaClass { get; init; }
    public string? Marker { get; init; }
    public string? MarkerClass { get; init; }
    public string? Border { get; init; }
    public string? BorderPen { get; init; }
    public LineKind BorderKind { get; init; }
    public double BorderWidth { get; init; }
    public string? Text { get; init; }
    public string? TextPen { get; init; }
    public int TextSize { get; init; }
}
