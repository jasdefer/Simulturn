using System.Collections.Immutable;
using Simulturn.Core.Rules.Model;
using Simulturn.Web.Client.Drawing;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.Map;

/// <summary>
/// The ring of a field: the mix of an army, clockwise and starting at the top, in the pen of its owner.
/// </summary>
/// <param name="Remembered">
/// Whether the mix is what was seen last. The age of the field does not tell it: what you train is
/// seen now, on a field whose matter is remembered too.
/// </param>
public sealed record FieldRing(Pen Pen, ImmutableArray<RingPart> Parts, bool Remembered = false);

/// <summary>
/// One part of a ring: how many units of a type, and how far they are.
/// </summary>
/// <param name="Leaving">Whether some of them are ordered to leave the field: the part is pale.</param>
public readonly record struct RingPart(Unit Unit, int Count, LineKind Kind, bool Leaving = false);

/// <summary>
/// The part of a circle that belongs to one part of a ring, in degrees as <see cref="ScreenPoint.Polar"/> takes them.
/// </summary>
public readonly record struct RingSpan(RingPart Part, double From, double To)
{
    public double Middle => (From + To) / 2;
}

/// <summary>
/// How a ring is shared among its parts. Every part is as long as its share of the units, but never
/// shorter than its sign needs: one square among fifty units is still seen.
/// </summary>
public static class RingLayout
{
    /// <summary>
    /// The least a part takes: the room of its sign. All types there and all of them in training still fit.
    /// </summary>
    public const double LeastDegrees = 32;

    private const double Top = -90;

    public static ImmutableArray<RingSpan> Of(ImmutableArray<RingPart> parts)
    {
        int units = parts.Sum(part => part.Count);
        double shared = 360 - LeastDegrees * parts.Length;
        // The sign stands in the middle of its part: a part alone starts at the bottom and has it at the top.
        double from = parts.Length == 1 ? Top - 180 : Top;
        ImmutableArray<RingSpan>.Builder spans = ImmutableArray.CreateBuilder<RingSpan>(parts.Length);
        foreach (RingPart part in parts)
        {
            double to = from + LeastDegrees + shared * part.Count / units;
            spans.Add(new RingSpan(part, from, to));
            from = to;
        }
        return spans.MoveToImmutable();
    }
}
