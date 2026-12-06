using System.Collections.Immutable;
using Simulturn.Core.Assessment;
using Simulturn.Core.Model;

namespace Simulturn.Core.Test.Assessment;

public sealed class CompositionsTest
{
    [Test]
    public void Uniform_SpreadsTheUnitsOverEveryTypeAloneEveryPairAndAllWithTheSameWeight()
    {
        ImmutableArray<ArmyVariant> variants = Compositions.Uniform(12);

        variants.Select(x => x.Army).ShouldBe(
        [
            new Army() { Triangle = 12 },
            new Army() { Circle = 12 },
            new Army() { Square = 12 },
            new Army() { Triangle = 6, Circle = 6 },
            new Army() { Triangle = 6, Square = 6 },
            new Army() { Circle = 6, Square = 6 },
            new Army() { Triangle = 4, Circle = 4, Square = 4 }
        ], ignoreOrder: true);
        variants.ShouldAllBe(x => x.Weight == 1.0 / 7);
    }

    [Test]
    public void Uniform_OfUnitsThatDoNotDivideEvenly_KeepsEveryUnit()
    {
        Compositions.Uniform(5).ShouldAllBe(x => x.Army.Total == 5 && x.Army.Dot == 0);
    }

    [Test]
    public void Uniform_WithoutUnits_IsOneEmptyArmy()
    {
        Compositions.Uniform(0).ShouldHaveSingleItem().ShouldBe(new ArmyVariant(Army.Empty, 1));
    }
}
