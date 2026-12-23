using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;
using Simulturn.Test.Common;
using System.Collections.Frozen;
using System.Collections.Immutable;

namespace Simulturn.Core.Test.Rules;

/// <summary>
/// The axis space upgrade: every axis of the player gives more space, the ones that stand when
/// the level completes and the ones built later.
/// </summary>
public sealed class SpaceUpgradeTest
{
    private static readonly Hexagon _start = new(-1, 0);
    private static readonly Hexagon _opponentStart = new(1, 0);

    /// <summary>
    /// A line of three hexagons. Player01 starts with a plane and two axes (30 space) and can
    /// research the axis space upgrade at home (level 1: +1 space per axis, level 2: +2).
    /// Player02 starts with a plane, an axis and two squares that cross the line in one turn.
    /// </summary>
    private static readonly GameSettings _gameSettings = TestSettings.Create(Maps.Line(-1, 1)
            .SetItem(_start, Maps.Start("Player01", matter: 0, compound: new Compound() { Plane = 1, Axis = 2 }).WithResearch(Upgrade.AxisSpace))
            .SetItem(_opponentStart, Maps.Start("Player02", matter: 0, army: new Army() { Square = 2 }, compound: new Compound() { Plane = 1, Axis = 1 })),
        startMatter: 1000) with
    {
        MovementRange = new Army() { Triangle = 1, Circle = 1, Square = 2, Dot = 1 }
    };

    private static GameSettings WithStartUpgrades(string playerId, params Upgrade[] upgrades)
    {
        return _gameSettings with
        {
            StartUpgrades = new Dictionary<string, ImmutableArray<Upgrade>>() { [playerId] = [.. upgrades] }.ToFrozenDictionary()
        };
    }

    private static int FreeSpace(PlayerState player)
    {
        return player.AvailableSpace - player.UsedSpace;
    }

    [Test]
    public void AxisSpaceUpgrade_AsStartUpgrade_RaisesTheSpaceOfEveryAxisOfThatPlayerOnly()
    {
        var levelOne = StartState.Of(WithStartUpgrades("Player01", Upgrade.AxisSpace));
        var levelTwo = StartState.Of(WithStartUpgrades("Player01", Upgrade.AxisSpace, Upgrade.AxisSpace));

        levelOne.PlayerStates["Player01"].AvailableSpace.ShouldBe(10 + 2 * 11);
        levelOne.PlayerStates["Player02"].AvailableSpace.ShouldBe(10 + 10);
        levelTwo.PlayerStates["Player01"].AvailableSpace.ShouldBe(10 + 2 * 12);
    }

    [Test]
    public void AxisSpaceUpgrade_ResearchedDuringTheGame_RaisesTheSpaceOfTheAxesThatStand()
    {
        // Arrange
        var state = StartState.Of(_gameSettings);
        var research = TestCommands.CommandsToDictionary([("Player01", _start, new Command() { Research = Upgrade.AxisSpace })]);

        // Act
        var pending = state.AfterTurn(research);
        var completed = pending.PlayUntilResearchesComplete("Player01");

        // Assert
        pending.PlayerStates["Player01"].AvailableSpace.ShouldBe(30);
        completed.PlayerStates["Player01"].UpgradeLevels[Upgrade.AxisSpace].ShouldBe((byte)1);
        completed.PlayerStates["Player01"].AvailableSpace.ShouldBe(10 + 2 * 11);
    }

    [Test]
    public void Outlook_CountsAResearchFromTheTurnAfterItCompletes()
    {
        // Arrange: the research of level 1 gives each of the two axes one more space.
        var state = StartState.Of(_gameSettings);
        Dictionary<Hexagon, Command> research = Command.Create((_start, new Command() { Research = Upgrade.AxisSpace }));
        PlayerGameState view = FogOfWar.GetPlayerGameState(state, "Player01");
        int free = Costs.Budget(_gameSettings, view.PlayerState, research).Space;
        ushort completion = Schedule.ResearchCompletion(view.Turn, _gameSettings.NextUpgradeLevel(Upgrade.AxisSpace, 0)!);
        ushort target = (ushort)(completion + 1);

        // Act: the forecast with the research as an order, and with the research pending.
        int forecastAtCompletion = FreeSpace(Outlook.At(view, research, completion));
        int forecastAtOrder = FreeSpace(Outlook.At(view, research, target));
        state = state.AfterTurn(new Dictionary<string, Dictionary<Hexagon, Command>>() { { "Player01", research } });
        int forecastWhilePending = FreeSpace(Outlook.At(FogOfWar.GetPlayerGameState(state, "Player01"), new Dictionary<Hexagon, Command>(), target));
        while (state.Turn < target)
        {
            state = state.AfterEmptyTurn();
        }

        // Assert: the forecast is the space the turn resolution leaves.
        PlayerState player = state.PlayerStates["Player01"];
        forecastAtCompletion.ShouldBe(free);
        forecastAtOrder.ShouldBe(free + 2);
        forecastAtOrder.ShouldBe(FreeSpace(player));
        forecastWhilePending.ShouldBe(FreeSpace(player));
    }

    [Test]
    public void AxisBuiltWithTheUpgrade_GivesTheRaisedSpace()
    {
        // Arrange
        var state = StartState.Of(WithStartUpgrades("Player01", Upgrade.AxisSpace));
        var construction = TestCommands.CommandsToDictionary([("Player01", _start, new Command() { Construction = new Compound() { Axis = 1 } })]);

        // Act
        var built = state.AfterTurn(construction).AfterEmptyTurn().AfterEmptyTurn();

        // Assert
        built.PlayerStates["Player01"].Compounds[_start].Axis.ShouldBe((short)3);
        built.PlayerStates["Player01"].AvailableSpace.ShouldBe(10 + 3 * 11);
    }

    [Test]
    public void DestroyedAxis_TakesItsRaisedSpaceAlong()
    {
        // Arrange: two squares deal 10 damage, the armor of one axis.
        var state = StartState.Of(WithStartUpgrades("Player01", Upgrade.AxisSpace));
        var attack = TestCommands.MovementsToDictionary([("Player02", _opponentStart, _start, new Army() { Square = 2 })]);

        // Act: Player01 moves its dots away, so nothing fights.
        var away = TestCommands.MovementsToDictionary([("Player01", _start, new Hexagon(0, 0), state.PlayerStates["Player01"].Armies[_start])]);
        away["Player02"] = attack["Player02"];
        var destroyed = state.AfterTurn(away);

        // Assert
        destroyed.PlayerStates["Player01"].Compounds[_start].ShouldBe(new Compound() { Plane = 1, Axis = 1 });
        destroyed.PlayerStates["Player01"].AvailableSpace.ShouldBe(10 + 11);
    }

    [Test]
    public void AxisSpaceUpgrade_ActsOnNoUnitAndStaysOutOfAFight()
    {
        var levels = ImmutableDictionary<Upgrade, byte>.Empty.Add(Upgrade.AxisSpace, 2);

        UpgradeRules.ActingOn(_gameSettings, levels, new Army() { Triangle = 3, Circle = 3, Square = 3, Dot = 3 }).ShouldBeEmpty();
    }
}
