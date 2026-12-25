using Simulturn.Core.Rules.Model;

namespace Simulturn.Core.Test.Rules;

public sealed class ArmyTest
{
    private static readonly Army _army = new() { Triangle = 3, Circle = 5, Square = 4, Dot = 1 };

    [Test]
    public void ScaleAndFloor_RoundsEveryUnitTypeDown()
    {
        _army.ScaleAndFloor(0.5).ShouldBe(new Army() { Triangle = 1, Circle = 2, Square = 2, Dot = 0 });
    }

    [Test]
    public void ScaleAndRound_RoundsEveryUnitTypeToTheNearestAndAHalfToTheEvenOne()
    {
        _army.ScaleAndRound(0.5).ShouldBe(new Army() { Triangle = 2, Circle = 2, Square = 2, Dot = 0 });
        _army.ScaleAndRound(1.7).ShouldBe(new Army() { Triangle = 5, Circle = 8, Square = 7, Dot = 2 });
    }
}
