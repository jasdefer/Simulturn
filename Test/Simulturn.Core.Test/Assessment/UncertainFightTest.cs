using System.Collections.Immutable;
using Simulturn.Core.Assessment;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Setup;
using Simulturn.Test.Common;

namespace Simulturn.Core.Test.Assessment;

public sealed class UncertainFightTest
{
    private const string Player = "Player01";
    private const string Opponent = "Player02";
    private const string Third = "Player03";
    private static readonly GameSettings _settings = TestSettings.Create(Maps.Line(-1, 1)
        .SetItem(new Hexagon(-1, 0), Maps.Start(Player))
        .SetItem(new Hexagon(1, 0), Maps.Start(Opponent)));

    private static readonly ImmutableDictionary<Upgrade, byte> _none = ImmutableDictionary<Upgrade, byte>.Empty;

    private static Dictionary<string, Combatant> Own(Army army)
    {
        return new() { { Player, new Combatant() { Army = army } } };
    }

    [Test]
    public void Outcomes_FightEveryCombinationOfTheVariantsWeighedByTheProductOfTheirWeights()
    {
        Dictionary<string, UncertainArmy> opponents = new()
        {
            { Opponent, new UncertainArmy(_none, [new ArmyVariant(new Army() { Triangle = 4 }, 0.25), new ArmyVariant(new Army() { Circle = 4 }, 0.75)]) },
            { Third, new UncertainArmy(_none, [new ArmyVariant(new Army() { Square = 2 }, 0.5), new ArmyVariant(new Army() { Dot = 2 }, 0.5)]) }
        };

        ImmutableArray<WeightedFight> outcomes = UncertainFight.Outcomes(_settings, Own(new Army() { Square = 6 }), opponents);

        outcomes.Length.ShouldBe(4);
        outcomes.Sum(x => x.Weight).ShouldBe(1, 1e-9);
        WeightedFight circlesAndDots = outcomes.Single(x => x.Fight.Armies[Opponent].Circle == 4 && x.Fight.Armies[Third].Dot == 2);
        circlesAndDots.Weight.ShouldBe(0.375, 1e-9);
        circlesAndDots.Fight.Losses.ShouldBe(Combat.Fight(_settings, new Dictionary<string, Combatant>()
        {
            { Player, new Combatant() { Army = new Army() { Square = 6 } } },
            { Opponent, new Combatant() { Army = new Army() { Circle = 4 } } },
            { Third, new Combatant() { Army = new Army() { Dot = 2 } } }
        }).Losses, ignoreOrder: true);
    }

    [Test]
    public void Outcomes_LeaveOutVariantsWithoutWeightAndEmptyArmies()
    {
        Dictionary<string, UncertainArmy> opponents = new()
        {
            { Opponent, new UncertainArmy(_none, [new ArmyVariant(new Army() { Triangle = 4 }, 0), new ArmyVariant(Army.Empty, 1)]) }
        };

        WeightedFight outcome = UncertainFight.Outcomes(_settings, Own(new Army() { Square = 6 }), opponents).ShouldHaveSingleItem();

        outcome.Fight.Armies.Keys.ShouldBe([Player]);
        outcome.Fight.Survivors(Player).ShouldBe(new Army() { Square = 6 });
        outcome.Fight.Survivors(Opponent).ShouldBe(Army.Empty);
    }

    [Test]
    public void Outcomes_FightTheOpponentWithItsUpgrades()
    {
        ImmutableDictionary<Upgrade, byte> upgrades = _none.Add(Upgrade.CircleExponent, 1);
        Dictionary<string, UncertainArmy> opponents = new()
        {
            { Opponent, new UncertainArmy(upgrades, [new ArmyVariant(new Army() { Circle = 4 }, 1)]) }
        };

        WeightedFight outcome = UncertainFight.Outcomes(_settings, Own(new Army() { Triangle = 6 }), opponents).ShouldHaveSingleItem();

        outcome.Fight.UpgradeLevels[Opponent].ShouldBe(UpgradeRules.ActingOn(_settings, upgrades, new Army() { Circle = 4 }));
    }

    [Test]
    public void Mean_RoundsEveryTypeToWholeUnits()
    {
        Army mean = UncertainFight.Mean([(new Army() { Square = 3 }, 0.5), (new Army() { Square = 4, Dot = 1 }, 0.5)]);

        mean.ShouldBe(new Army() { Square = 4, Dot = 0 });
        UncertainFight.Mean([]).ShouldBe(Army.Empty);
    }
}
