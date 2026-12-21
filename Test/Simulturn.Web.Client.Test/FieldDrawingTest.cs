using System.Globalization;
using System.Text.RegularExpressions;
using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Web.Client.Map;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.Test;

public sealed partial class FieldDrawingTest
{
    private static readonly Hexagon _hexagon = new(1, 2);

    [Test]
    public void Of_AnEmptyField_DrawsNothing()
    {
        DrawnField field = FieldDrawing.Of(new FieldChannels(_hexagon));

        field.Area.ShouldBeNull();
        field.Border.ShouldBeNull();
        field.Marker.ShouldBeNull();
        field.Text.ShouldBeNull();
    }

    [Test]
    public void Of_AFieldOnTheMap_LiesWhereHexLayoutPutsIt()
    {
        DrawnField field = FieldDrawing.Of(new FieldChannels(_hexagon));

        field.Center.ShouldBe(HexLayout.Center(_hexagon, FieldDrawing.Size));
    }

    [Test]
    public void Of_TheSameChannels_DrawTheSameLines()
    {
        FieldChannels channels = new(_hexagon)
        {
            Center = new FieldNumber("140", Pen.Ink, NumberWeight.Quiet, Marker.Matter),
            Area = Pen.Own,
            Border = new FieldBorder(Pen.Own, LineKind.Dashed)
        };

        FieldDrawing.Of(channels).ShouldBe(FieldDrawing.Of(channels));
    }

    [Test]
    public void Of_AWash_IsDrawnInThePenOfItsPlayer()
    {
        DrawnField field = FieldDrawing.Of(new FieldChannels(_hexagon) { Area = Pen.Second });

        field.Area.ShouldNotBeNull();
        field.AreaClass.ShouldBe("wash pen-second");
    }

    [Test]
    public void Of_AQuietNumber_IsSmallerThanAStrongOne()
    {
        DrawnField quiet = FieldDrawing.Of(new FieldChannels(_hexagon) { Center = new FieldNumber("140", Pen.Ink, NumberWeight.Quiet) });
        DrawnField strong = FieldDrawing.Of(new FieldChannels(_hexagon) { Center = new FieldNumber("140", Pen.Own) });

        quiet.TextSize.ShouldBeLessThan(strong.TextSize);
    }

    [Test]
    public void Of_ANumberWithoutAMarker_HasNoHighlighter()
    {
        DrawnField field = FieldDrawing.Of(new FieldChannels(_hexagon) { Center = new FieldNumber("140", Pen.Ink) });

        field.Marker.ShouldBeNull();
        field.MarkerClass.ShouldBeNull();
    }

    [Test]
    [Arguments(Marker.Matter, "marker-matter")]
    [Arguments(Marker.Vision, "marker-vision")]
    public void Of_AMarkedNumber_HasTheHighlighterOfItsMarker(Marker marker, string expected)
    {
        DrawnField field = FieldDrawing.Of(new FieldChannels(_hexagon) { Center = new FieldNumber("140", Pen.Ink, Marker: marker) });

        field.Marker.ShouldNotBeNull();
        field.MarkerClass.ShouldBe(expected);
    }

    [Test]
    public void Of_TheHighlighter_IsAsLongAsItsNumber()
    {
        double shortStroke = Width(FieldDrawing.Of(new FieldChannels(_hexagon) { Center = new FieldNumber("7", Pen.Ink, Marker: Marker.Matter) }).Marker!);
        double longStroke = Width(FieldDrawing.Of(new FieldChannels(_hexagon) { Center = new FieldNumber("7350", Pen.Ink, Marker: Marker.Matter) }).Marker!);

        // Every digit of --numbers is at least half as wide as it is high.
        longStroke.ShouldBeGreaterThan(shortStroke + 3 * FieldDrawing.TextSize(NumberWeight.Strong) * 0.5);
    }

    [Test]
    public void Of_APencilBorder_StartsWiderThanASolidOne()
    {
        DrawnField pencil = FieldDrawing.Of(new FieldChannels(_hexagon) { Border = new FieldBorder(Pen.Own, LineKind.Pencil) });
        DrawnField solid = FieldDrawing.Of(new FieldChannels(_hexagon) { Border = new FieldBorder(Pen.Own, LineKind.Solid) });

        pencil.BorderWidth.ShouldBeGreaterThan(solid.BorderWidth);
        pencil.BorderPen.ShouldBe("pen-own");
        pencil.BorderKind.ShouldBe(LineKind.Pencil);
    }

    [Test]
    public void Grid_TwoNeighbors_ShareOneEdge()
    {
        FieldDrawing.Grid(new HashSet<Hexagon> { Hexagon.Origin, new(1, 0) }).Length.ShouldBe(11);
    }

    [Test]
    public void ViewBox_OneField_HoldsTheFieldAndItsMargin()
    {
        FieldDrawing.ViewBox([Hexagon.Origin]).ShouldBe("-50 -50 100 100");
    }

    [Test]
    public void ViewBox_NoField_IsEmpty()
    {
        FieldDrawing.ViewBox([]).ShouldBe("0 0 0 0");
    }

    // The width of a path: from the leftmost to the rightmost of its points.
    private static double Width(string path)
    {
        double[] xs = [.. Pairs().Matches(path).Select(match => double.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture))];
        return xs.Max() - xs.Min();
    }

    [GeneratedRegex(@"(-?[\d.]+) (-?[\d.]+)")]
    private static partial Regex Pairs();
}
