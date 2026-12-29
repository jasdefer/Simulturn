using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.Test;

public sealed class SignStrokesTest
{
    private static readonly SignStrokes[] _all =
    [
        .. Enum.GetValues<Unit>().Select(SignStrokes.Of),
        .. Enum.GetValues<Building>().Select(SignStrokes.Of)
    ];

    [Test]
    [Arguments(Unit.Dot, 1)]
    [Arguments(Unit.Triangle, 3)]
    [Arguments(Unit.Circle, 1)]
    [Arguments(Unit.Square, 4)]
    public void EveryLineOfAUnit_IsOneStroke(Unit unit, int strokes)
    {
        SignStrokes.Of(unit).Paths.Length.ShouldBe(strokes);
    }

    [Test]
    [Arguments(Building.Plane, 6)]
    [Arguments(Building.Axis, 3)]
    [Arguments(Building.Dome, 3)]
    [Arguments(Building.Pyramid, 4)]
    [Arguments(Building.Cube, 9)]
    public void EveryLineOfABuilding_IsOneStroke(Building building, int strokes)
    {
        SignStrokes.Of(building).Paths.Length.ShouldBe(strokes);
    }

    [Test]
    public void EveryStroke_StartsWhereThePenIs()
    {
        SignStrokes.Of(Unit.Triangle).Paths.ShouldBe(["M0 -45L45 35", "M45 35L-45 35", "M-45 35L0 -45"]);
        SignStrokes.Of(Unit.Square).Paths.ShouldBe(["M-35 -35h70", "M35 -35v70", "M35 35h-70", "M-35 35L-35 -35"]);
    }

    [Test]
    public void EverySign_HasItsOwnRhythm()
    {
        _all.Select(sign => (sign.Paths.Length, sign.Milliseconds)).Distinct().Count().ShouldBe(_all.Length);
    }

    [Test]
    public void ABuilding_IsDrawnWithAHeavierHandThanAUnit()
    {
        Enum.GetValues<Unit>().ShouldAllBe(unit => !SignStrokes.Of(unit).Heavy);
        Enum.GetValues<Building>().ShouldAllBe(building => SignStrokes.Of(building).Heavy);
    }

    [Test]
    public void EverySign_IsDrawnWithinHalfASecond()
    {
        _all.ShouldAllBe(sign => sign.Paths.Length * sign.Milliseconds <= 500);
    }
}
