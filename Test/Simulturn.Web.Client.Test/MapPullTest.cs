using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Web.Client.Map;

namespace Simulturn.Web.Client.Test;

public sealed class MapPullTest
{
    private static readonly Hexagon _home = new(0, 0);
    private static readonly Hexagon _neighbor = new(1, 0);
    private static readonly Hexagon _tooFar = new(3, 0);

    [Test]
    public void LetGoWhereItWasPressed_IsAClick()
    {
        MapPull pull = Pressed();

        pull.IsPulling.ShouldBeFalse();
        pull.Target.ShouldBeNull();
        pull.LetGo().IsClick.ShouldBeTrue();
    }

    [Test]
    public void PulledOntoADestination_ComesToThatAndIsNoClick()
    {
        MapPull pull = Pressed().Leave().Enter(_neighbor);

        pull.IsPulling.ShouldBeTrue();
        pull.Target.ShouldBe(new FieldPull(_home, _neighbor, null));
        pull.IsClick.ShouldBeFalse();
    }

    [Test]
    public void PulledOffTheRing_TakesItsTypeAlong()
    {
        Pressed(Unit.Circle).Leave().Enter(_neighbor).Target.ShouldBe(new FieldPull(_home, _neighbor, Unit.Circle));
    }

    [Test]
    public void PulledOntoAnotherField_ComesToNothing()
    {
        Pressed().Leave().Enter(_tooFar).Target.ShouldBeNull();
        Pressed().Leave().Enter(_neighbor).Leave().Target.ShouldBeNull("the mouse is on no field any more");
    }

    [Test]
    public void PulledAwayAndBack_ComesToNothingAndIsNoClick()
    {
        MapPull pull = Pressed().Leave().Enter(_neighbor).Leave().Enter(_home);

        pull.Target.ShouldBeNull();
        pull.LetGo().IsClick.ShouldBeFalse("the browser tells of a click there");
    }

    [Test]
    public void LetGo_EndsThePull()
    {
        MapPull pull = Pressed().Leave().Enter(_neighbor).LetGo();

        pull.IsHeld.ShouldBeFalse();
        pull.IsPulling.ShouldBeFalse();
        pull.Target.ShouldBeNull();
    }

    private static MapPull Pressed(Unit? only = null) => new(_home, only, [_neighbor]);
}
