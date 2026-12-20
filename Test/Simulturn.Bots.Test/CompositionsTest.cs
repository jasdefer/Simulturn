using Simulturn.Bots.Catalog.Rules;
using Simulturn.Core.Assessment;
using Simulturn.Core.Rules.Model;

namespace Simulturn.Bots.Test;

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

    [Test]
    public void Weighted_GivesEveryMixWhatTheExpectedMixCoversOfIt()
    {
        // Half triangles, half circles: the pair is covered fully, a type alone to half, every
        // mix with squares not at all.
        ImmutableArray<ArmyVariant> variants = Compositions.Weighted(12, ExpectedMix.Of(new Army() { Triangle = 1, Circle = 1 }));

        double total = 0.5 + 0.5 + 1;
        double Weight(Army army) => variants.Single(x => x.Army == army).Weight;
        Weight(new Army() { Triangle = 6, Circle = 6 }).ShouldBe(1 / total, 1e-9);
        Weight(new Army() { Triangle = 4, Circle = 4, Square = 4 }).ShouldBe(0);
        Weight(new Army() { Triangle = 12 }).ShouldBe(0.5 / total, 1e-9);
        Weight(new Army() { Square = 12 }).ShouldBe(0);
        variants.Sum(x => x.Weight).ShouldBe(1, 1e-9);
    }

    [Test]
    public void Weighted_WithoutAnExpectation_WeighsEveryMixTheSame()
    {
        Compositions.Weighted(12, ExpectedMix.Of(new Army() { Dot = 3 })).ShouldBe(Compositions.Uniform(12));
    }

    [Test]
    public void Expected_IsTheLastSurvivorsAndTheUnitsBeyondThemInTheSharesOfTheTrainingSlots()
    {
        // 6 squares are known, 4 more units are seen, a dome and a pyramid train circles and
        // triangles: 12 squares, 4 triangles and 4 circles in whole units.
        ExpectedMix expected = Compositions.Expected(new Army() { Square = 6 }, 10, new Army() { Triangle = 1, Circle = 1, Dot = 2 });

        expected.ShouldBe(ExpectedMix.Of(new Army() { Square = 12, Triangle = 4, Circle = 4 }));
        expected[Unit.Square].ShouldBe(0.6, 1e-9);
    }

    [Test]
    public void Expected_WithoutKnownTrainingSlots_SpreadsTheUnitsBeyondTheLastSurvivorsEvenly()
    {
        Compositions.Expected(new Army() { Square = 6 }, 9, Army.Empty).ShouldBe(ExpectedMix.Of(new Army() { Square = 21, Triangle = 3, Circle = 3 }));
    }

    [Test]
    public void Expected_WithoutKnowledge_IsNone()
    {
        Compositions.Expected(Army.Empty, 9, new Army() { Dot = 1 }).ShouldBe(ExpectedMix.None);
    }
}
