using System.Collections.Immutable;
using System.Globalization;
using System.Text.RegularExpressions;
using Simulturn.Core.Rules.Model;
using Simulturn.Web.Client.Drawing;

namespace Simulturn.Web.Client.Signs;

/// <summary>
/// How a sign is drawn by hand: its lines, one stroke of the pen after the other, and how long each
/// of them takes. What is seen of the pen and what is heard of it both follow from here, so a sign
/// is told by its strokes with the eyes closed, too.
/// An arrow of the map has its strokes too (<c>EdgeDrawing.ArrowStrokes</c>).
/// </summary>
/// <param name="Paths">
/// The strokes, each the <c>d</c> of an SVG path. The ones of a sign are drawn in a box of
/// their own around the origin; whoever draws a sign with them lays them over it.
/// </param>
/// <param name="Milliseconds">How long one stroke takes.</param>
/// <param name="Heavy">Whether the pen is pressed hard, which is heard: a building sounds heavier than a unit.</param>
public sealed partial record SignStrokes(ImmutableArray<string> Paths, int Milliseconds, bool Heavy)
{
    private const double Size = 100;

    public static SignStrokes Of(Unit unit)
    {
        string sign = SignPaths.Of(unit, default, Size);
        // What is round is drawn without lifting the pen.
        return unit switch
        {
            Unit.Dot => new([sign], 90, Heavy: false),
            Unit.Triangle => new([.. Lines(sign)], 85, Heavy: false),
            Unit.Circle => new([sign], 270, Heavy: false),
            Unit.Square => new([.. Lines(sign)], 70, Heavy: false),
            _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, "Unknown unit.")
        };
    }

    public static SignStrokes Of(Building building)
    {
        int milliseconds = building switch
        {
            Building.Plane => 65,
            Building.Axis => 120,
            Building.Dome => 140,
            Building.Pyramid => 100,
            Building.Cube => 50,
            _ => throw new ArgumentOutOfRangeException(nameof(building), building, "Unknown building.")
        };
        return new([.. Lines(SignPaths.Of(building, default, Size))], milliseconds, Heavy: true);
    }

    // Every line of a path as a path of its own, in the order they are drawn.
    private static IEnumerable<string> Lines(string path)
    {
        ScreenPoint start = default;
        ScreenPoint pen = default;
        foreach (Match part in Part.Matches(path))
        {
            double[] values = [.. part.Groups["values"].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(value => double.Parse(value, CultureInfo.InvariantCulture))];
            ScreenPoint last = pen;
            char command = part.Value[0];
            pen = command switch
            {
                'M' or 'L' => new ScreenPoint(values[0], values[1]),
                'l' => new ScreenPoint(last.X + values[0], last.Y + values[1]),
                'H' => last with { X = values[0] },
                'h' => last with { X = last.X + values[0] },
                'V' => last with { Y = values[0] },
                'v' => last with { Y = last.Y + values[0] },
                'A' => new ScreenPoint(values[5], values[6]),
                'Z' => start,
                _ => throw new InvalidOperationException($"No sign is drawn with {command}.")
            };
            if (command == 'M')
            {
                start = pen;
            }
            else
            {
                yield return $"M{Sketch.Point(last)}" + (command == 'Z' ? $"L{Sketch.Point(start)}" : part.Value);
            }
        }
    }

    [GeneratedRegex("[A-Za-z](?<values>[^A-Za-z]*)")]
    private static partial Regex Part { get; }
}
