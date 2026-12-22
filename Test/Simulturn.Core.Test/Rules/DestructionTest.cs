using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;
using Simulturn.Test.Common;
using System.Collections.Frozen;
using System.Collections.Immutable;

namespace Simulturn.Core.Test.Rules;

public sealed class DestructionTest
{
    private static readonly Hexagon _player1Start = new Hexagon(-1, 0);
    private static readonly Hexagon _player2Start = new Hexagon(1, 0);

    /// <summary>
    /// A map of 3 hexagons in a line. Player01 starts without an army on a plane and a cube,
    /// Player02 with 10 squares that cross the whole line in one turn.
    /// A square deals 5 structure damage, a dot 1. An axis has 10 armor, a cube 20, a plane 30.
    /// </summary>
    private static readonly GameSettings _gameSettings = TestSettings.Create(Maps.Line(-1, 1)
        .SetItem(_player1Start, Maps.Start("Player01", army: Army.Empty, compound: new Compound() { Plane = 1, Cube = 1 }))
        .SetItem(_player2Start, Maps.Start("Player02", army: new Army() { Square = 10 }))) with
    {
        MovementRange = new Army() { Triangle = 1, Circle = 1, Square = 2, Dot = 1 }
    };

    private static readonly ImmutableDictionary<Upgrade, byte> _noUpgrades = ImmutableDictionary<Upgrade, byte>.Empty;

    [Test]
    public void ArmyWithTheDamageOfTheArmor_DestroysTheBuilding()
    {
        Destruction.Of(_gameSettings, _noUpgrades, new Army() { Square = 6 }, new Compound() { Plane = 1 }).ShouldBe(new Compound() { Plane = 1 });
    }

    [Test]
    public void ArmyWithLessDamageThanTheArmor_DestroysNothing()
    {
        Destruction.Of(_gameSettings, _noUpgrades, new Army() { Square = 5 }, new Compound() { Plane = 1 }).ShouldBe(Compound.Empty);
        Destruction.Of(_gameSettings, _noUpgrades, Army.Empty, new Compound() { Axis = 1 }).ShouldBe(Compound.Empty);
    }

    [Test]
    public void Damage_IsSpentOnTheLowestArmorFirst()
    {
        Compound compound = new() { Axis = 1, Cube = 1, Plane = 1 };

        Destruction.Of(_gameSettings, _noUpgrades, new Army() { Square = 6 }, compound).ShouldBe(new Compound() { Axis = 1, Cube = 1 });
    }

    [Test]
    public void DamageLeftOver_IsLost()
    {
        // 35 damage: the axis takes 10, the remaining 25 are not enough for the plane.
        Compound compound = new() { Axis = 1, Plane = 1 };

        Destruction.Of(_gameSettings, _noUpgrades, new Army() { Square = 7 }, compound).ShouldBe(new Compound() { Axis = 1 });
    }

    [Test]
    public void EveryUnitType_AddsItsStructureDamage()
    {
        // 5 dots and a square deal 10 damage together.
        Destruction.Of(_gameSettings, _noUpgrades, new Army() { Dot = 5, Square = 1 }, new Compound() { Axis = 2 }).ShouldBe(new Compound() { Axis = 1 });
    }

    [Test]
    public void Army_DestroysNoMoreBuildingsThanThereAre()
    {
        Destruction.Of(_gameSettings, _noUpgrades, new Army() { Square = 10 }, new Compound() { Axis = 2 }).ShouldBe(new Compound() { Axis = 2 });
    }

    [Test]
    public void TurnResolution_DestroysWhatTheRuleForecasts()
    {
        // Arrange
        GameState state = new(_gameSettings);
        Army squares = new() { Square = 10 };
        Compound forecast = Destruction.Of(_gameSettings, _noUpgrades, squares, state.PlayerStates["Player01"].Compounds[_player1Start]);

        // Act
        TurnResult result = state.ResolveTurn(TestCommands.MovementsToDictionary([
            ("Player02", _player2Start, _player1Start, squares)
        ]));

        // Assert
        forecast.ShouldBe(new Compound() { Plane = 1, Cube = 1 });
        result.Report.Destructions.ShouldHaveSingleItem()
            .ShouldBe(new DestructionReport(_player1Start, "Player02", "Player01", forecast));
    }

    private static ImmutableDictionary<Upgrade, byte> Levels(Upgrade upgrade, byte level)
    {
        return ImmutableDictionary<Upgrade, byte>.Empty.Add(upgrade, level);
    }

    [Test]
    public void StructureDamageUpgrade_RaisesTheDamageOfItsUnitByItsLevel()
    {
        // A square deals 5 damage, 7 at level 1 and 10 at level 2. A plane has 30 armor.
        var plane = new Compound() { Plane = 1 };

        Destruction.Of(_gameSettings, _noUpgrades, new Army() { Square = 5 }, plane).ShouldBe(Compound.Empty);
        Destruction.Of(_gameSettings, Levels(Upgrade.SquareStructureDamage, 1), new Army() { Square = 4 }, plane).ShouldBe(Compound.Empty);
        Destruction.Of(_gameSettings, Levels(Upgrade.SquareStructureDamage, 1), new Army() { Square = 5 }, plane).ShouldBe(plane);
        Destruction.Of(_gameSettings, Levels(Upgrade.SquareStructureDamage, 2), new Army() { Square = 3 }, plane).ShouldBe(plane);
    }

    [Test]
    public void StructureDamageUpgrade_LeavesTheOtherUnitTypesAsTheyAre()
    {
        var levels = Levels(Upgrade.SquareStructureDamage, 2);

        Destruction.StructureDamage(_gameSettings, levels).ShouldBe(_gameSettings.StructureDamage.AddUnit(Unit.Square, 5));
        Destruction.Of(_gameSettings, levels, new Army() { Triangle = 5 }, new Compound() { Plane = 1 }).ShouldBe(Compound.Empty);
    }

    [Test]
    public void TurnResolution_DestroysWithTheUpgradesOfTheAttacker()
    {
        // Arrange: five squares deal 25 damage, 50 with level 2. The cube has 20 armor, the plane 30.
        GameSettings settings = _gameSettings with
        {
            StartUpgrades = new Dictionary<string, ImmutableArray<Upgrade>>()
            {
                ["Player02"] = [Upgrade.SquareStructureDamage, Upgrade.SquareStructureDamage]
            }.ToFrozenDictionary()
        };
        var attack = TestCommands.MovementsToDictionary([("Player02", _player2Start, _player1Start, new Army() { Square = 5 })]);

        // Act
        TurnResult plain = new GameState(_gameSettings).ResolveTurn(attack);
        TurnResult upgraded = new GameState(settings).ResolveTurn(attack);

        // Assert
        plain.Report.Destructions.ShouldHaveSingleItem().Buildings.ShouldBe(new Compound() { Cube = 1 });
        upgraded.Report.Destructions.ShouldHaveSingleItem().Buildings.ShouldBe(new Compound() { Plane = 1, Cube = 1 });
    }

    [Test]
    public void StructureDamageUpgrade_ChangesNoFightAndStaysOutOfIt()
    {
        var levels = Levels(Upgrade.SquareStructureDamage, 2);

        UpgradeRules.ActingOn(_gameSettings, levels, new Army() { Square = 3 }).ShouldBeEmpty();
        Combat.GetExponent(_gameSettings, levels).ShouldBe(_gameSettings.FightExponent);
    }
}
