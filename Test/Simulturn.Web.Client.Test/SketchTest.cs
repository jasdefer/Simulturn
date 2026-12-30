using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Web.Client.Drawing;
using Simulturn.Web.Client.Map;

namespace Simulturn.Web.Client.Test;

public sealed class SketchTest
{
    private const double Size = 30;

    [Test]
    public void Random_WithTheSameSeed_GivesTheSameValues()
    {
        SketchRandom first = new(42);
        SketchRandom second = new(42);

        for (int roll = 0; roll < 100; roll++)
        {
            first.Next().ShouldBe(second.Next());
        }
    }

    [Test]
    public void Random_GivesValuesFromZeroUpToOne()
    {
        SketchRandom random = new(7);

        for (int roll = 0; roll < 1000; roll++)
        {
            double value = random.Next();
            value.ShouldBeGreaterThanOrEqualTo(0);
            value.ShouldBeLessThan(1);
        }
    }

    [Test]
    public void Random_FollowsFromItsSeedAlone()
    {
        // The values are part of the look: a change of the dice redraws every field.
        SketchRandom random = new(1);

        random.Next().ShouldBe(0.6270739405881613, 1e-12);
        random.Next().ShouldBe(0.002735721180215478, 1e-12);
    }

    [Test]
    public void Outline_OfAFieldDrawnAgain_IsTheSame()
    {
        Hexagon hexagon = new(3, -2);

        string first = Sketch.Outline(HexLayout.CornerPoints(hexagon, Size), SketchRandom.Of(hexagon, 0));
        string second = Sketch.Outline(HexLayout.CornerPoints(hexagon, Size), SketchRandom.Of(hexagon, 0));

        second.ShouldBe(first);
    }

    [Test]
    public void Outline_OfAnotherField_ShakesDifferently()
    {
        ScreenPoint center = new(0, 0);

        string first = Sketch.Outline(HexLayout.CornerPoints(center, Size), SketchRandom.Of(new Hexagon(0, 0), 0));
        string second = Sketch.Outline(HexLayout.CornerPoints(center, Size), SketchRandom.Of(new Hexagon(1, 0), 0));

        second.ShouldNotBe(first);
    }

    [Test]
    public void Outline_OfAnotherLayerOfTheField_ShakesDifferently()
    {
        Hexagon hexagon = new(1, 1);

        string first = Sketch.Outline(HexLayout.CornerPoints(hexagon, Size), SketchRandom.Of(hexagon, 0));
        string second = Sketch.Outline(HexLayout.CornerPoints(hexagon, Size), SketchRandom.Of(hexagon, 1));

        second.ShouldNotBe(first);
    }

    [Test]
    public void Random_OfTwoHexagonsWithSwappedCoordinates_Differs()
    {
        SketchRandom.Of(new Hexagon(1, 2), 0).Next().ShouldNotBe(SketchRandom.Of(new Hexagon(2, 1), 0).Next());
    }

    [Test]
    public void Line_WithoutWobble_IsStraightFromPointToPoint()
    {
        string line = Sketch.Line(new ScreenPoint(0, 0), new ScreenPoint(10, 0), new SketchRandom(1), wobble: 0);

        line.ShouldBe("M0 0Q5 0 10 0");
    }

    [Test]
    public void Highlight_WithoutWobble_IsABandAroundTheCenterWithSlantedEnds()
    {
        string highlight = Sketch.Highlight(new ScreenPoint(0, 0), 20, 10, new SketchRandom(1), wobble: 0);

        highlight.ShouldBe("M-8 -5Q2 -5 12 -5L8 5Q-2 5 -12 5Z");
    }

    [Test]
    public void Line_StaysWithinItsWobble()
    {
        SketchRandom random = new(5);
        for (int line = 0; line < 100; line++)
        {
            string path = Sketch.Line(new ScreenPoint(0, 0), new ScreenPoint(100, 0), random, wobble: 2);

            double[] numbers = [.. path.Split('M', 'Q', ' ').Where(x => x.Length > 0).Select(x => double.Parse(x, System.Globalization.CultureInfo.InvariantCulture))];
            numbers.Length.ShouldBe(6);
            numbers[0].ShouldBeInRange(-1.85, 0.05);
            numbers[1].ShouldBeInRange(-1.05, 1.05);
            numbers[3].ShouldBeInRange(-1.85, 1.85);
            numbers[4].ShouldBeInRange(99.95, 101.85);
            numbers[5].ShouldBeInRange(-1.05, 1.05);
        }
    }

    [Test]
    public void Outline_HasOneLinePerSide()
    {
        string outline = Sketch.Outline(HexLayout.CornerPoints(new ScreenPoint(0, 0), Size), new SketchRandom(1));

        outline.Count(character => character == 'M').ShouldBe(6);
    }

    [Test]
    public void Area_IsOneClosedShapeWithEveryCorner()
    {
        string area = Sketch.Area(HexLayout.CornerPoints(new ScreenPoint(0, 0), Size), new SketchRandom(1));

        area.ShouldStartWith("M");
        area.ShouldEndWith("Z");
        area.Count(character => character == 'L').ShouldBe(5);
    }

    [Test]
    public void Hatching_FillsTheCircleWithLinesOfTheSpacing()
    {
        string hatching = Sketch.Hatching(new ScreenPoint(0, 0), radius: 10, spacing: 2, new SketchRandom(1));

        hatching.Count(character => character == 'M').ShouldBe(10);
    }

    [Test]
    public void Hatching_Falling_IsTheSameSeenInAMirror()
    {
        // Without a shake the two differ in nothing but the side.
        string rising = Sketch.Hatching(new ScreenPoint(0, 0), radius: 10, spacing: 20, new SketchRandom(1), wobble: 0);
        string falling = Sketch.Hatching(new ScreenPoint(0, 0), radius: 10, spacing: 20, new SketchRandom(1), wobble: 0, falling: true);

        rising.ShouldBe("M-9.4 -3.3Q-6.4 -6.4 -3.3 -9.4");
        falling.ShouldBe("M9.4 -3.3Q6.4 -6.4 3.3 -9.4");
    }

    [Test]
    public void Arrow_IsALineAndTheTwoStrokesOfItsHead()
    {
        string arrow = Sketch.Arrow(new ScreenPoint(0, 0), new ScreenPoint(50, 0), head: 6, new SketchRandom(1));

        arrow.Count(character => character == 'M').ShouldBe(3);
    }

    [Test]
    public void Arrow_FromAPointToItself_IsNothing()
    {
        Sketch.Arrow(new ScreenPoint(3, 3), new ScreenPoint(3, 3), head: 6, new SketchRandom(1)).ShouldBe("");
    }

    [Test]
    public void Number_HasOneDecimalAndAPoint()
    {
        Sketch.Number(12.349).ShouldBe("12.3");
        Sketch.Number(-0.5).ShouldBe("-0.5");
        Sketch.Number(7).ShouldBe("7");
    }
}
