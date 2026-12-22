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
/// The functions of <see cref="Occupancy"/> on their own. That the validators and the turn
/// resolution follow them is shown by the tests of the rules that ask there.
/// </summary>
public sealed class OccupancyTest
{
    [Test]
    public void TrainingSlots_AreOnePerBuildingOfTheTrainingType()
    {
        var compound = new Compound() { Plane = 1, Dome = 2, Pyramid = 3, Cube = 4, Axis = 5 };

        Occupancy.TrainingSlots(compound).ShouldBe(new Army() { Dot = 1, Circle = 2, Triangle = 3, Square = 4 });
    }

    [Test]
    public void FreeTrainingSlots_AreTheSlotsWithoutTheTrainings()
    {
        var compound = new Compound() { Plane = 1, Pyramid = 3 };
        var trainings = new Army() { Dot = 1, Triangle = 1 };

        Occupancy.FreeTrainingSlots(compound, trainings).ShouldBe(new Army() { Dot = 0, Triangle = 2 });
    }

    [Test]
    public void FreeTrainingSlots_AreNegativeWhereATrainingHasNoBuilding()
    {
        var compound = new Compound() { Plane = 1 };
        var trainings = new Army() { Dot = 1, Circle = 2 };

        Occupancy.FreeTrainingSlots(compound, trainings).ShouldBe(new Army() { Circle = -2 });
    }

    [Test]
    public void FreeDots_AreTheDotsWithoutOnePerConstruction()
    {
        var army = new Army() { Dot = 5, Triangle = 3 };
        var constructions = new Compound() { Axis = 1, Dome = 2 };

        Occupancy.FreeDots(army, constructions).ShouldBe(2);
    }

    [Test]
    public void FreeDots_AreNegativeWhereAConstructionHasNoDot()
    {
        var army = new Army() { Dot = 1, Square = 4 };
        var constructions = new Compound() { Plane = 2 };

        Occupancy.FreeDots(army, constructions).ShouldBe(-1);
    }

    [Test]
    public void HoldsResearch_NeedsADot()
    {
        Occupancy.HoldsResearch(new Army() { Dot = 1 }).ShouldBeTrue();
        Occupancy.HoldsResearch(new Army() { Triangle = 5, Circle = 5, Square = 5 }).ShouldBeFalse();
        Occupancy.HoldsResearch(Army.Empty).ShouldBeFalse();
    }

    [Test]
    public void ProvidedSpace_IsTheSpaceOfEveryBuilding()
    {
        GameSettings settings = TestSettings.Create(Maps.Line(-1, 1));
        var compound = new Compound() { Plane = 1, Axis = 2, Dome = 3 };

        Occupancy.ProvidedSpace(settings, ImmutableDictionary<Upgrade, byte>.Empty, compound).ShouldBe(settings.ProvidedSpace.Plane + 2 * settings.ProvidedSpace.Axis + 3 * settings.ProvidedSpace.Dome);
    }

    private static readonly Hexagon _home = new(-1, 0);
    private static readonly Dictionary<Hexagon, Command> _noOrders = [];

    /// <summary>
    /// Player01 starts on a line of 3 hexagons with a plane (10 space) and 5 dots (5 space).
    /// An axis builds 2 turns and gives 10 space, a dot trains 1 turn and takes 1.
    /// </summary>
    private static readonly GameSettings _spaceSettings = TestSettings.Create(Maps.Line(-1, 1)
        .SetItem(_home, Maps.Start("Player01"))
        .SetItem(new Hexagon(1, 0), Maps.Start("Player02")));

    private static readonly Dictionary<Hexagon, Command> _axisAndDot = Command.Create(
        (_home, new Command() { Construction = new Compound() { Axis = 1 }, Training = new Army() { Dot = 1 } }));

    [Test]
    public void FreeSpace_OfTheCurrentTurn_IsTheSpaceOfTheBudget()
    {
        PlayerGameState view = FogOfWar.GetPlayerGameState(new GameState(_spaceSettings), "Player01");

        Occupancy.FreeSpace(view, _axisAndDot, view.Turn).ShouldBe(Costs.Budget(_spaceSettings, view.PlayerState, _axisAndDot).Space);
        Occupancy.FreeSpace(view, _axisAndDot, view.Turn).ShouldBe(4);
    }

    [Test]
    public void FreeSpace_CountsAnOrderedBuildingFromTheTurnAfterItCompletes()
    {
        PlayerGameState view = FogOfWar.GetPlayerGameState(new GameState(_spaceSettings), "Player01");
        ushort completion = Schedule.ConstructionCompletion(_spaceSettings, view.Turn, Building.Axis);

        Occupancy.FreeSpace(view, _axisAndDot, completion).ShouldBe(4);
        Occupancy.FreeSpace(view, _axisAndDot, (ushort)(completion + 1)).ShouldBe(14);
    }

    [Test]
    public void FreeSpace_GivesTheSpaceTheTurnResolutionLeaves()
    {
        // Arrange: Player01 orders an axis and a dot, then waits until the axis gives its space.
        GameState state = new(_spaceSettings);
        ushort target = (ushort)(Schedule.ConstructionCompletion(_spaceSettings, state.Turn, Building.Axis) + 1);
        int forecastAtOrder = Occupancy.FreeSpace(FogOfWar.GetPlayerGameState(state, "Player01"), _axisAndDot, target);

        // Act
        state = state.AfterTurn(new Dictionary<string, Dictionary<Hexagon, Command>>() { { "Player01", _axisAndDot } });
        int forecastWhilePending = Occupancy.FreeSpace(FogOfWar.GetPlayerGameState(state, "Player01"), _noOrders, target);
        while (state.Turn < target)
        {
            state = state.AfterEmptyTurn();
        }

        // Assert
        PlayerState player = state.PlayerStates["Player01"];
        forecastAtOrder.ShouldBe(player.AvailableSpace - player.UsedSpace);
        forecastWhilePending.ShouldBe(player.AvailableSpace - player.UsedSpace);
    }

    [Test]
    public void FreeSpace_OfAnEarlierTurn_Throws()
    {
        PlayerGameState view = FogOfWar.GetPlayerGameState(new GameState(_spaceSettings).AfterEmptyTurn(), "Player01");

        Should.Throw<ArgumentOutOfRangeException>(() => Occupancy.FreeSpace(view, _noOrders, (ushort)(view.Turn - 1)));
    }
}
