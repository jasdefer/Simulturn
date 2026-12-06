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
    public void Weighted_GivesEveryMixWhatTheKnownTrainingSlotsCoverOfIt()
    {
        // Half the slots train triangles, half circles: the pair is covered fully, the even mix to
        // two thirds, a type alone to half, squares alone not at all.
        ImmutableArray<ArmyVariant> variants = Compositions.Weighted(12, new Army() { Triangle = 1, Circle = 1 });

        double total = 0.5 + 0.5 + 0 + 1 + 0.5 + 0.5 + 2.0 / 3;
        double Weight(Army army) => variants.Single(x => x.Army == army).Weight;
        Weight(new Army() { Triangle = 6, Circle = 6 }).ShouldBe(1 / total, 1e-9);
        Weight(new Army() { Triangle = 4, Circle = 4, Square = 4 }).ShouldBe(2.0 / 3 / total, 1e-9);
        Weight(new Army() { Triangle = 12 }).ShouldBe(0.5 / total, 1e-9);
        Weight(new Army() { Square = 12 }).ShouldBe(0);
        variants.Sum(x => x.Weight).ShouldBe(1, 1e-9);
    }

    [Test]
    public void Weighted_WithoutAKnownTrainingSlot_WeighsEveryMixTheSame()
    {
        Compositions.Weighted(12, new Army() { Dot = 3 }).ShouldBe(Compositions.Uniform(12));
    }

    [Test]
    public void Uniform_WithoutUnits_IsOneEmptyArmy()
    {
        Compositions.Uniform(0).ShouldHaveSingleItem().ShouldBe(new ArmyVariant(Army.Empty, 1));
    }
}
