using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Web.Client.Drawing;
using Simulturn.Web.Client.Map;

namespace Simulturn.Web.Client.Test;

public sealed class HexLayoutTest
{
    private const double Size = 30;
    private const double Tolerance = 1e-9;

    [Test]
    public void Center_OfTheOrigin_IsTheOriginOfTheScreen()
    {
        HexLayout.Center(Hexagon.Origin, Size).ShouldBe(new ScreenPoint(0, 0));
    }

    [Test]
    public void Center_OfEveryNeighbor_IsOneFieldWidthAway()
    {
        Hexagon hexagon = new(2, -1);
        ScreenPoint center = HexLayout.Center(hexagon, Size);

        foreach (Hexagon neighbor in hexagon.Neighbors())
        {
            HexLayout.Center(neighbor, Size).DistanceTo(center).ShouldBe(Math.Sqrt(3) * Size, Tolerance);
        }
    }

    [Test]
    public void Center_OfTheNeighborToTheRight_LiesToTheRight()
    {
        ScreenPoint center = HexLayout.Center(new Hexagon(1, 0), Size);

        center.X.ShouldBe(Math.Sqrt(3) * Size, Tolerance);
        center.Y.ShouldBe(0, Tolerance);
    }

    [Test]
    public void Center_OfAHexagonWithALargerY_LiesFurtherDown()
    {
        HexLayout.Center(new Hexagon(0, 1), Size).Y.ShouldBe(1.5 * Size, Tolerance);
    }

    [Test]
    public void CornerPoints_AreSixPointsOneSizeFromTheCenter()
    {
        Hexagon hexagon = new(-1, 3);
        ScreenPoint center = HexLayout.Center(hexagon, Size);

        var corners = HexLayout.CornerPoints(hexagon, Size);

        corners.Length.ShouldBe(6);
        foreach (ScreenPoint corner in corners)
        {
            corner.DistanceTo(center).ShouldBe(Size, Tolerance);
        }
    }

    [Test]
    public void CornerPoints_StartUpperRightAndTurnClockwise()
    {
        var corners = HexLayout.CornerPoints(Hexagon.Origin, Size);

        corners[0].X.ShouldBeGreaterThan(0);
        corners[0].Y.ShouldBeLessThan(0);
        corners[2].X.ShouldBe(0, Tolerance);
        corners[2].Y.ShouldBe(Size, Tolerance);
        corners[5].X.ShouldBe(0, Tolerance);
        corners[5].Y.ShouldBe(-Size, Tolerance);
    }

    [Test]
    public void CornerPoints_AroundACenterWithASmallerSize_LieInsideTheField()
    {
        ScreenPoint center = new(40, 60);

        var corners = HexLayout.CornerPoints(center, Size * 0.8);

        foreach (ScreenPoint corner in corners)
        {
            corner.DistanceTo(center).ShouldBe(Size * 0.8, Tolerance);
        }
    }

    [Test]
    public void Edge_ToEveryNeighbor_IsSharedByBothHexagons()
    {
        Hexagon hexagon = new(1, 1);
        ScreenPoint center = HexLayout.Center(hexagon, Size);

        foreach (Hexagon neighbor in hexagon.Neighbors())
        {
            ScreenPoint neighborCenter = HexLayout.Center(neighbor, Size);

            (ScreenPoint from, ScreenPoint to) = HexLayout.Edge(hexagon, neighbor, Size);

            from.DistanceTo(to).ShouldBe(Size, Tolerance);
            from.DistanceTo(center).ShouldBe(Size, Tolerance);
            to.DistanceTo(center).ShouldBe(Size, Tolerance);
            from.DistanceTo(neighborCenter).ShouldBe(Size, Tolerance);
            to.DistanceTo(neighborCenter).ShouldBe(Size, Tolerance);
        }
    }

    [Test]
    public void Edge_SeenFromTheNeighbor_HasTheSameTwoCorners()
    {
        Hexagon hexagon = new(0, 0);
        Hexagon neighbor = new(1, -1);

        (ScreenPoint from, ScreenPoint to) = HexLayout.Edge(hexagon, neighbor, Size);
        (ScreenPoint backFrom, ScreenPoint backTo) = HexLayout.Edge(neighbor, hexagon, Size);

        backFrom.DistanceTo(to).ShouldBe(0, Tolerance);
        backTo.DistanceTo(from).ShouldBe(0, Tolerance);
    }

    [Test]
    public void Degrees_TurnClockwiseFromTheRightAsTheScreenDoes()
    {
        HexLayout.Degrees(Hexagon.Origin, Hexagon.Directions[0]).ShouldBe(0, Tolerance);
        HexLayout.Degrees(Hexagon.Origin, Hexagon.Directions[1]).ShouldBe(-60, Tolerance);
        HexLayout.Degrees(Hexagon.Origin, Hexagon.Directions[5]).ShouldBe(60, Tolerance);
    }

    [Test]
    public void DirectionName_IsDifferentForEveryNeighbor()
    {
        Hexagon.Directions.Select(direction => HexLayout.DirectionName(Hexagon.Origin, direction))
            .ShouldBe(["right", "upper right", "upper left", "left", "lower left", "lower right"]);
    }

    [Test]
    public void Edge_ToAHexagonThatIsNoNeighbor_Throws()
    {
        Should.Throw<ArgumentException>(() => HexLayout.Edge(Hexagon.Origin, new Hexagon(2, 0), Size));
    }
}
