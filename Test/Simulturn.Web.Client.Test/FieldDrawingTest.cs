using System.Globalization;
using System.Text.RegularExpressions;
using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Web.Client.Drawing;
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
        field.Number.ShouldBeNull();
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

        field.Area.ShouldNotBeNull().Pen.ShouldBe(Pen.Second);
    }

    [Test]
    public void Of_AQuietNumber_IsSmallerThanAStrongOne()
    {
        DrawnField quiet = FieldDrawing.Of(new FieldChannels(_hexagon) { Center = new FieldNumber("140", Pen.Ink, NumberWeight.Quiet) });
        DrawnField strong = FieldDrawing.Of(new FieldChannels(_hexagon) { Center = new FieldNumber("140", Pen.Own) });

        quiet.Number.ShouldNotBeNull().Size.ShouldBeLessThan(strong.Number.ShouldNotBeNull().Size);
    }

    [Test]
    public void Of_ANumberWithoutAMarker_HasNoHighlighter()
    {
        DrawnField field = FieldDrawing.Of(new FieldChannels(_hexagon) { Center = new FieldNumber("140", Pen.Ink) });

        field.Number.ShouldNotBeNull().Marker.ShouldBeNull();
    }

    [Test]
    [Arguments(Marker.Matter, "marker-matter")]
    [Arguments(Marker.Vision, "marker-vision")]
    public void Of_AMarkedNumber_HasTheHighlighterOfItsMarker(Marker marker, string expected)
    {
        DrawnField field = FieldDrawing.Of(new FieldChannels(_hexagon) { Center = new FieldNumber("140", Pen.Ink, Marker: marker) });

        field.Number.ShouldNotBeNull().Marker.ShouldNotBeNull().Kind.ShouldBe(marker);
        marker.CssClass.ShouldBe(expected);
    }

    [Test]
    public void Of_TheHighlighter_IsAsLongAsItsNumber()
    {
        double shortStroke = Width(MarkerOf(FieldDrawing.Of(new FieldChannels(_hexagon) { Center = new FieldNumber("7", Pen.Ink, Marker: Marker.Matter) })));
        double longStroke = Width(MarkerOf(FieldDrawing.Of(new FieldChannels(_hexagon) { Center = new FieldNumber("7350", Pen.Ink, Marker: Marker.Matter) })));

        // Every digit of --numbers is at least half as wide as it is high.
        longStroke.ShouldBeGreaterThan(shortStroke + 3 * FieldDrawing.TextSize(NumberWeight.Strong) * 0.5);
    }

    [Test]
    public void Of_APencilBorder_StartsWiderThanASolidOne()
    {
        DrawnField pencil = FieldDrawing.Of(new FieldChannels(_hexagon) { Border = new FieldBorder(Pen.Own, LineKind.Pencil) });
        DrawnField solid = FieldDrawing.Of(new FieldChannels(_hexagon) { Border = new FieldBorder(Pen.Own, LineKind.Solid) });

        DrawnBorder pencilBorder = pencil.Border.ShouldNotBeNull();
        pencilBorder.Width.ShouldBeGreaterThan(solid.Border.ShouldNotBeNull().Width);
        pencilBorder.Pen.ShouldBe(Pen.Own);
        pencilBorder.Kind.ShouldBe(LineKind.Pencil);
    }

    [Test]
    public void Of_ARememberedField_IsHatchedInsteadOfFilledAndTellsItsAge()
    {
        FieldChannels seen = new(_hexagon) { Center = new FieldNumber("9", Pen.Second), Area = Pen.Second };

        DrawnField field = FieldDrawing.Of(seen with { Age = 4 });

        field.Area.ShouldBeNull();
        DrawnMemory memory = field.Memory.ShouldNotBeNull();
        memory.Pen.ShouldBe(Pen.Second);
        memory.Age.ShouldBe("t−4");
        field.Number.ShouldNotBeNull().Center.Y.ShouldBeLessThan(memory.AgeCenter.Y);
        FieldDrawing.Of(seen).Memory.ShouldBeNull();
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

    [Test]
    public void Outline_TheSameDice_DrawTheSameLineAroundTheCenter()
    {
        ScreenPoint center = new(52, 52);

        FieldDrawing.Outline(center, SketchRandom.Of("field")).ShouldBe(FieldDrawing.Outline(center, SketchRandom.Of("field")));
    }

    private static string MarkerOf(DrawnField field) => field.Number.ShouldNotBeNull().Marker.ShouldNotBeNull().Path;

    // The width of a path: from the leftmost to the rightmost of its points.
    private static double Width(string path)
    {
        double[] xs = [.. Pairs().Matches(path).Select(match => double.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture))];
        return xs.Max() - xs.Min();
    }

    [GeneratedRegex(@"(-?[\d.]+) (-?[\d.]+)")]
    private static partial Regex Pairs();
}
