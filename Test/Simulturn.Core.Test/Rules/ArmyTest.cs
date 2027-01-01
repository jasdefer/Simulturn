using Simulturn.Core.Rules.Extensions;
using Simulturn.Core.Rules.Model;

namespace Simulturn.Core.Test.Rules;

public sealed class ArmyTest
{
    private static readonly Army _army = new() { Triangle = 3, Circle = 5, Square = 4, Dot = 1 };

    [Test]
    public void ScaleToTotal_GivesTheMissingUnitsToTheLargestRemainders()
    {
        // 1.2, 2, 1.6 and 0.4: one unit is missing after rounding down.
        _army.ScaleToTotal(0.4, 5).ShouldBe(new Army() { Triangle = 1, Circle = 2, Square = 2, Dot = 0 });
    }

    [Test]
    public void ScaleToTotal_OfEqualRemainders_FollowsTheOrderOfTheUnits()
    {
        Army even = new() { Triangle = 2, Circle = 2, Square = 2 };

        even.ScaleToTotal(5 / 6d, 5).ShouldBe(new Army() { Triangle = 2, Circle = 2, Square = 1 });
    }

    [Test]
    public void ScaleAndRound_RoundsEveryUnitTypeToTheNearestAndAHalfToTheEvenOne()
    {
        _army.ScaleAndRound(0.5).ShouldBe(new Army() { Triangle = 2, Circle = 2, Square = 2, Dot = 0 });
        _army.ScaleAndRound(1.7).ShouldBe(new Army() { Triangle = 5, Circle = 8, Square = 7, Dot = 2 });
    }

    [Test]
    public void UnitTypes_AreTheOnesWithUnitsInTheOrderOfTheEnum()
    {
        new Army() { Triangle = 2, Dot = 1 }.UnitTypes.ShouldBe([Unit.Dot, Unit.Triangle]);
        Army.Empty.UnitTypes.ShouldBeEmpty();
    }

    [Test]
    public void BuildingTypes_AreTheOnesWithBuildingsInTheOrderOfTheEnum()
    {
        new Compound() { Plane = 1, Cube = 2 }.BuildingTypes.ShouldBe(new[] { Building.Plane, Building.Cube }.Order());
        Compound.Empty.BuildingTypes.ShouldBeEmpty();
    }
}
