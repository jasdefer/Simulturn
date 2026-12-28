using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Web.Client.Drawing;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.Test;

public sealed class SignPathsTest
{
    private static readonly ScreenPoint _center = new(50, 50);

    [Test]
    public void EveryUnit_HasItsOwnShape()
    {
        string[] shapes = [.. Enum.GetValues<Unit>().Select(unit => SignPaths.Of(unit, _center, 20))];

        shapes.ShouldAllBe(shape => shape.Length > 0);
        shapes.Distinct().Count().ShouldBe(shapes.Length);
    }

    [Test]
    public void EveryBuilding_HasItsOwnShape()
    {
        string[] shapes = [.. Enum.GetValues<Building>().Select(building => SignPaths.Of(building, _center, 20))];

        shapes.ShouldAllBe(shape => shape.Length > 0);
        shapes.Distinct().Count().ShouldBe(shapes.Length);
    }

    [Test]
    public void EveryCornerMark_HasItsOwnShape()
    {
        string[] shapes = [.. Enum.GetValues<CornerMark>().Select(mark => SignPaths.Of(mark, _center, 20))];

        shapes.ShouldAllBe(shape => shape.Length > 0);
        shapes.Distinct().Count().ShouldBe(shapes.Length);
    }

    [Test]
    [Arguments(CornerMark.Research, 1, -1)]
    [Arguments(CornerMark.Fight, -1, -1)]
    [Arguments(CornerMark.Cancelled, -1, 1)]
    [Arguments(CornerMark.Done, 1, 1)]
    public void Place_OfACornerMark_IsItsCornerOfTheField(CornerMark mark, int right, int down)
    {
        ScreenPoint place = SignPaths.Place(mark, _center, 30);

        Math.Sign(place.X - _center.X).ShouldBe(right);
        Math.Sign(place.Y - _center.Y).ShouldBe(down);
        place.DistanceTo(_center).ShouldBeLessThan(30 * Math.Sqrt(3) / 2);
    }

    [Test]
    public void EveryPen_HasItsOwnClass()
    {
        string[] classes = [.. Enum.GetValues<Pen>().Select(pen => pen.CssClass)];

        classes.Distinct().Count().ShouldBe(classes.Length);
    }
}
