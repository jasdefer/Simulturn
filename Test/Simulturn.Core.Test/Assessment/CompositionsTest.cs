using System.Collections.Immutable;
using Simulturn.Core.Assessment;
using Simulturn.Core.Model;
using Simulturn.Core.Model.Report;
using Simulturn.Core.Model.Upgrades;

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
    public void Expected_IsTheKnownArmyAndTheUnitsBeyondItInTheSharesOfTheTrainingSlots()
    {
        // 6 squares are known, 4 more units are seen, a dome and a pyramid train circles and triangles.
        Army expected = Compositions.Expected(new Army() { Square = 6 }, 10, new Army() { Triangle = 1, Circle = 1, Dot = 2 });

        expected.ShouldBe(new Army() { Square = 12, Triangle = 4, Circle = 4 });
    }

    [Test]
    public void Expected_WithoutKnownTrainingSlots_SpreadsTheUnitsBeyondTheKnownArmyEvenly()
    {
        Compositions.Expected(new Army() { Square = 6 }, 9, Army.Empty).ShouldBe(new Army() { Square = 21, Triangle = 3, Circle = 3 });
    }

    [Test]
    public void Expected_WithoutKnowledge_IsEmpty()
    {
        Compositions.Expected(Army.Empty, 9, new Army() { Dot = 1 }).ShouldBe(Army.Empty);
    }

    [Test]
    public void SurvivorsOf_AddsUpWhatTheOpponentsKeptWithoutDotsAndWithoutNeutralArmies()
    {
        PlayerTurnReport report = new()
        {
            Fights = ImmutableDictionary<Hexagon, FightReport>.Empty
                .Add(new Hexagon(0, 0), Fight(("Player01", new Army() { Square = 5 }, new Army() { Square = 5 }), ("Player02", new Army() { Circle = 6, Dot = 2 }, new Army() { Circle = 1, Dot = 2 })))
                .Add(new Hexagon(1, 0), Fight(("Player01", new Army() { Square = 2 }, Army.Empty), (Neutral.Id, new Army() { Dot = 3 }, new Army() { Dot = 3 })))
        };

        Compositions.SurvivorsOf(report, "Player01").ShouldBe(new Army() { Circle = 5 });
        Compositions.SurvivorsOf(PlayerTurnReport.Empty, "Player01").ShouldBeNull();
    }

    private static FightReport Fight(params (string Player, Army Army, Army Losses)[] sides)
    {
        return new FightReport()
        {
            Armies = sides.ToImmutableDictionary(x => x.Player, x => x.Army),
            Losses = sides.ToImmutableDictionary(x => x.Player, x => x.Losses),
            UpgradeLevels = sides.ToImmutableDictionary(x => x.Player, _ => ImmutableDictionary<Upgrade, byte>.Empty)
        };
    }

    [Test]
    public void Uniform_WithoutUnits_IsOneEmptyArmy()
    {
        Compositions.Uniform(0).ShouldHaveSingleItem().ShouldBe(new ArmyVariant(Army.Empty, 1));
    }
}
