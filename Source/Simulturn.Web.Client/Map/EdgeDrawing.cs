using System.Collections.Immutable;
using System.Globalization;
using Simulturn.Core.Rules.Model;
using Simulturn.Web.Client.Drawing;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.Map;

/// <summary>
/// How what lies between two fields is drawn, in the units of the map: the arrows and the tips. It
/// lies on the edge, and where something leads the other way over the same one both keep to their
/// right (<see cref="FieldWay.SharesEdge"/>).
/// </summary>
public static class EdgeDrawing
{
    // An arrow, in parts of the size of a field: its corners, from its middle along the way and to the
    // right of it, and where its number stands. It lies on the edge between the fields, and beyond the
    // one of the chosen field, which is lifted and larger.
    private static readonly ImmutableArray<(double Along, double Aside)> _arrowCorners =
        [(-0.44, -0.136), (0.06, -0.17), (0.06, -0.32), (0.42, 0), (0.06, 0.32), (0.06, 0.17), (-0.44, 0.136)];
    private const double ArrowNumber = -0.09;
    private const double ArrowBeyondEdge = 0.235;
    private const double ArrowOutline = 1.6;
    private const double ArrowWobble = Sketch.Wobble * 0.35;
    private const int ArrowTextSize = 13;
    private const int ArrowLongTextSize = 10;
    private const int ArrowMilliseconds = 240;

    // A tip, in parts of the size: how far its base lies beyond the edge of the chosen field, how far from there its point and
    // its key, and half its base.
    private const double TipBeyondEdge = 0.06;
    private const double TipLength = 0.415;
    private const double TipKey = 0.145;
    private const double TipHalfWidth = 0.283;
    private const int TipTextSize = 11;

    // How far to its right a thing lies that shares the edge with another one coming the other way.
    private const double SharedEdge = 0.31;

    private const double Size = FieldDrawing.Size;

    // How far the edge of a field is from its center, while it lies on the map and while it is lifted. Its corners are further away.
    private static readonly double _edge = Size * Math.Cos(Math.PI / 6);
    private static readonly double _raisedEdge = _edge * FieldDrawing.Raised;

    private static readonly ScreenPoint _origin = new(0, 0);

    /// <summary>
    /// An arrow from one field to another with the number of its units in it.
    /// </summary>
    /// <param name="chosen">The chosen field, if there is one: on its edge the arrow lies further out.</param>
    /// <param name="sharesEdge">Whether something on the edge leads the other way.</param>
    public static DrawnArrow Of(FieldArrow arrow, Hexagon? chosen, bool sharesEdge)
    {
        FieldWay way = arrow.Way;
        double length = Center(way.From).DistanceTo(Center(way.To));
        double lifted = _raisedEdge + Size * ArrowBeyondEdge;
        double along = way.From == chosen ? lifted : way.To == chosen ? length - lifted : length / 2;
        double degrees = Degrees(way);
        ImmutableArray<ScreenPoint> corners = ArrowCorners(_origin, degrees, Size);
        // The direction is part of the dice: two arrows of a field are two drawings.
        SketchRandom random = SketchRandom.Of(way.From, FieldDrawing.Layers + (int)Math.Round(degrees));
        string count = arrow.Count.ToString(CultureInfo.InvariantCulture);
        return new DrawnArrow(
            Place(way, along, sharesEdge),
            Sketch.Shape(corners),
            Sketch.Outline(corners, random, ArrowWobble),
            ArrowOutline,
            _origin.Polar(degrees, Size * ArrowNumber),
            count,
            count.Length > 2 ? ArrowLongTextSize : ArrowTextSize);
    }

    /// <summary>
    /// The shape of an arrow alone, for a small one outside the map.
    /// </summary>
    public static string ArrowShape(FieldWay way, ScreenPoint middle, double size) => Sketch.Shape(ArrowCorners(middle, Degrees(way), size));

    /// <summary>
    /// How an arrow is drawn by hand: one stroke of a pen as broad as the arrow, from its end to its point.
    /// </summary>
    public static SignStrokes ArrowStrokes(FieldWay way)
    {
        double degrees = Degrees(way);
        string line = $"M{Sketch.Point(_origin.Polar(degrees, Size * _arrowCorners[0].Along))}L{Sketch.Point(_origin.Polar(degrees, Size * _arrowCorners[3].Along))}";
        return new SignStrokes([line], ArrowMilliseconds, Heavy: false);
    }

    /// <summary>
    /// The tip on the edge of the chosen field that points to a neighbor.
    /// </summary>
    /// <param name="sharesEdge">Whether something on the edge leads the other way.</param>
    public static DrawnTip Of(MapTip tip, bool sharesEdge)
    {
        double degrees = Degrees(tip.Way);
        return new DrawnTip(
            Place(tip.Way, _raisedEdge + Size * TipBeyondEdge, sharesEdge),
            _origin.Polar(degrees + 180, _raisedEdge - _edge),
            Sketch.Shape([_origin.Polar(degrees + 90, Size * TipHalfWidth), _origin.Polar(degrees, Size * TipLength), _origin.Polar(degrees - 90, Size * TipHalfWidth)]),
            _origin.Polar(degrees, Size * TipKey),
            TipTextSize);
    }

    // So far along the way, and to the right of it where the edge is shared.
    private static ScreenPoint Place(FieldWay way, double along, bool sharesEdge)
    {
        double degrees = Degrees(way);
        return Center(way.From).Polar(degrees, along).Polar(degrees + 90, sharesEdge ? Size * SharedEdge : 0);
    }

    private static ImmutableArray<ScreenPoint> ArrowCorners(ScreenPoint middle, double degrees, double size)
    {
        return [.. _arrowCorners.Select(corner => middle.Polar(degrees, size * corner.Along).Polar(degrees + 90, size * corner.Aside))];
    }

    private static double Degrees(FieldWay way) => HexLayout.Degrees(way.From, way.To);

    private static ScreenPoint Center(Hexagon hexagon) => HexLayout.Center(hexagon, Size);
}

/// <summary>
/// An arrow between two fields: where its middle lies and, drawn around it, the <c>d</c> of its shape,
/// its outline with its width, and the number in it with its center and size. So an arrow that lies
/// somewhere else is the same drawing, moved.
/// </summary>
public readonly record struct DrawnArrow(ScreenPoint Middle, string Shape, string Outline, double OutlineWidth, ScreenPoint CountCenter, string Count, int CountSize);

/// <summary>
/// A tip on the edge of the chosen field: where it stands on the edge and, drawn around that, where
/// the edge is while the field still lies on the map, the <c>d</c> of its shape, and the center and
/// size of its key.
/// </summary>
public readonly record struct DrawnTip(ScreenPoint Base, ScreenPoint Start, string Path, ScreenPoint KeyCenter, int KeySize);
