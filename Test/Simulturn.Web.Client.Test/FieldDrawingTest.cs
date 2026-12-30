using System.Globalization;
using System.Text.RegularExpressions;
using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Web.Client.Drawing;
using Simulturn.Web.Client.Map;
using Simulturn.Web.Client.Sheets;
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
    public void Of_TheLessIsSeen_TheDenserIsTheHatching()
    {
        DrawnHatching half = HatchingOf(SightLevel.Half).ShouldNotBeNull();
        DrawnHatching before = HatchingOf(SightLevel.Before).ShouldNotBeNull();
        DrawnHatching never = HatchingOf(SightLevel.Never).ShouldNotBeNull();

        HatchingOf(SightLevel.Full).ShouldBeNull();
        Lines(before).ShouldBeGreaterThan(Lines(half));
        Lines(never).ShouldBe(2 * Lines(before), "it has the lines of a memory both ways");
        never.Path.ShouldStartWith(before.Path);
        half.IsLight.ShouldBeTrue();
        before.IsLight.ShouldBeFalse();
        never.IsLight.ShouldBeFalse();

        static DrawnHatching? HatchingOf(SightLevel sight) => FieldDrawing.Of(new FieldChannels(_hexagon) { Sight = sight }).Hatching;
        static int Lines(DrawnHatching hatching) => hatching.Path.Count(character => character == 'M');
    }

    [Test]
    [Arguments(SightLevel.Half)]
    [Arguments(SightLevel.Before)]
    [Arguments(SightLevel.Never)]
    public void Of_AFieldThatIsNotFullySeen_ShowsEverythingElseAsIfItWere(SightLevel sight)
    {
        FieldChannels seen = new(_hexagon) { Center = new FieldNumber("9", Pen.Second), Foot = new FootNumber("3.4k", Pen.Ink), Area = Pen.Second };

        (FieldDrawing.Of(seen with { Sight = sight }) with { Hatching = null }).ShouldBe(FieldDrawing.Of(seen));
    }

    [Test]
    public void Of_AHatching_StaysInsideItsField()
    {
        DrawnField field = FieldDrawing.Of(new FieldChannels(_hexagon) { Sight = SightLevel.Never }, new ScreenPoint(0, 0));

        // A side of the field is this far from the center. The lines shake a little.
        Points(field.Hatching.ShouldNotBeNull().Path).Max(point => point.DistanceTo(field.Center)).ShouldBeLessThan(FieldDrawing.Size * Math.Sqrt(3) / 2 + 2);
    }

    [Test]
    [Arguments(1.0)]
    [Arguments(0.5)]
    [Arguments(0.25)]
    public void Of_ABar_IsFilledFromItsLeftEndByTheShare(double share)
    {
        DrawnBar bar = BarOf(share);

        DrawnMarker filling = bar.Filling.ShouldNotBeNull();
        filling.Kind.ShouldBe(Marker.Matter);
        // Both shake a little.
        Width(filling.Path).ShouldBe(Width(bar.Outline) * share, tolerance: 3);
        Points(filling.Path).Min(point => point.X).ShouldBe(Points(bar.Outline).Min(point => point.X), tolerance: 3);
    }

    [Test]
    public void Of_ABarWithNothingLeft_IsItsOutlineAlone()
    {
        BarOf(share: 0).Filling.ShouldBeNull();
        BarOf(share: 0).Outline.ShouldBe(BarOf(share: 1).Outline);
    }

    [Test]
    public void Of_ABarWithHardlyAnythingLeft_StillShowsIt()
    {
        Width(BarOf(share: 0.001).Filling.ShouldNotBeNull().Path).ShouldBeGreaterThan(1);
    }

    [Test]
    public void Of_ABar_StaysInsideTheBorder()
    {
        DrawnField field = FieldDrawing.Of(new FieldChannels(_hexagon) { Bar = new FieldBar(Marker.Matter, 1) }, new ScreenPoint(0, 0));

        // The sides of the border on the left and the right are this far from the center, and as high as half of its size each.
        double border = FieldDrawing.Size * 0.8;
        ScreenPoint[] outline = [.. Points(field.Bar.ShouldNotBeNull().Outline)];
        outline.Max(point => Math.Abs(point.X)).ShouldBeLessThan(border * Math.Sqrt(3) / 2);
        outline.Max(point => Math.Abs(point.Y)).ShouldBeLessThan(border / 2);
    }

    [Test]
    public void Of_ARing_StaysInsideTheBorderWithItsSigns()
    {
        FieldRing ring = new(Pen.Own, [new RingPart(Unit.Triangle, 5, LineKind.Solid), new RingPart(Unit.Square, 1, LineKind.Dashed), new RingPart(Unit.Dot, 40, LineKind.Solid)]);

        DrawnField field = FieldDrawing.Of(new FieldChannels(_hexagon) { Ring = ring }, new ScreenPoint(0, 0));

        DrawnRing drawn = field.Ring.ShouldNotBeNull();
        drawn.Pen.ShouldBe(Pen.Own);
        drawn.Parts.Select(part => part.Kind).ShouldBe([LineKind.Solid, LineKind.Dashed, LineKind.Solid]);
        // A side of the border is this far from the center.
        double border = FieldDrawing.Size * 0.8 * Math.Sqrt(3) / 2;
        foreach (string line in drawn.Parts.Select(part => part.Line).Where(line => line.Length > 0))
        {
            Points(line).Max(point => point.DistanceTo(field.Center)).ShouldBeLessThan(border - drawn.Width / 2);
        }
    }

    [Test]
    public void Of_ARingPartWithHardlyAnyUnits_IsItsSignAlone()
    {
        FieldRing ring = new(Pen.Own, [new RingPart(Unit.Triangle, 1000, LineKind.Solid), new RingPart(Unit.Square, 1, LineKind.Solid)]);

        DrawnRing drawn = FieldDrawing.Of(new FieldChannels(_hexagon) { Ring = ring }).Ring.ShouldNotBeNull();

        drawn.Parts[0].Line.ShouldNotBeEmpty();
        drawn.Parts[1].Line.ShouldBeEmpty();
        drawn.Parts[1].Sign.ShouldNotBeEmpty();
    }

    [Test]
    public void Of_AFoot_StandsSmallBelowTheNumber()
    {
        DrawnField field = FieldDrawing.Of(new FieldChannels(_hexagon)
        {
            Center = new FieldNumber("12", Pen.Own),
            Foot = new FootNumber("3.4k", Pen.Ink, Marker.Matter)
        });

        DrawnNumber number = field.Number.ShouldNotBeNull();
        DrawnNumber foot = field.Foot.ShouldNotBeNull();
        foot.Size.ShouldBeLessThan(number.Size);
        foot.Center.Y.ShouldBeGreaterThan(number.Center.Y);
        foot.Marker.ShouldNotBeNull().Kind.ShouldBe(Marker.Matter);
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

    [Test]
    public void Grips_AreOnePerTypeAndNoneForWhatIsStillInTraining()
    {
        FieldChannels chosen = new(_hexagon)
        {
            Ring = new FieldRing(Pen.Own,
            [
                new RingPart(Unit.Dot, 3, LineKind.Solid),
                new RingPart(Unit.Square, 2, LineKind.Solid, Leaving: true),
                new RingPart(Unit.Circle, 1, LineKind.Dashed)
            ])
        };

        FieldDrawing.Grips(chosen).Select(grip => grip.Unit).ShouldBe([Unit.Dot, Unit.Square]);
        FieldDrawing.Grips(new FieldChannels(_hexagon)).ShouldBeEmpty();
    }

    [Test]
    [Arguments(0, 0)]
    [Arguments(3, 0)]
    [Arguments(-2, 3)]
    public void Destination_AnywhereOnTheMap_LiesInsideItsField(int x, int y)
    {
        ScreenPoint center = HexLayout.Center(new Hexagon((short)x, (short)y), FieldDrawing.Size);

        Points(FieldDrawing.Destination(new Hexagon((short)x, (short)y), center))
            .ShouldAllBe(point => point.DistanceTo(center) > FieldDrawing.Size * 0.7 && point.DistanceTo(center) < FieldDrawing.Size);
    }

    private static DrawnBar BarOf(double share)
    {
        return FieldDrawing.Of(new FieldChannels(_hexagon) { Bar = new FieldBar(Marker.Matter, share) }).Bar.ShouldNotBeNull();
    }

    private static string MarkerOf(DrawnField field) => field.Number.ShouldNotBeNull().Marker.ShouldNotBeNull().Path;

    // The width of a path: from the leftmost to the rightmost of its points.
    private static double Width(string path)
    {
        double[] xs = [.. Points(path).Select(point => point.X)];
        return xs.Max() - xs.Min();
    }

    private static IEnumerable<ScreenPoint> Points(string path)
    {
        return Pairs().Matches(path).Select(match => new ScreenPoint(
            double.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture),
            double.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture)));
    }

    [GeneratedRegex(@"(-?[\d.]+) (-?[\d.]+)")]
    private static partial Regex Pairs();
}
