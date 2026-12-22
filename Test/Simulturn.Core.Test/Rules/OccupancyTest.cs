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

    private static readonly Hexagon _hexagon = new(0, 0);
    private static readonly Hexagon _neighbor = new(1, 0);

    [Test]
    public void On_PutsTheStateAndTheCommandsOfTheHexagonTogether()
    {
        PlayerState player = Player() with
        {
            Trainings = ImmutableDictionary<TurnHexagon, Army>.Empty.Add(new TurnHexagon(3, _hexagon), new Army() { Circle = 1 }),
            Constructions = ImmutableDictionary<TurnHexagon, Compound>.Empty.Add(new TurnHexagon(4, _hexagon), new Compound() { Axis = 1 }),
            Researches = ImmutableDictionary<Hexagon, Research>.Empty.Add(_hexagon, new Research(Upgrade.AxisSpace, 5))
        };
        var commands = new CommandsBuilder()
            .Train(_hexagon, new Army() { Dot = 1 })
            .Construct(_hexagon, new Compound() { Cube = 1 })
            .Move(_hexagon, _neighbor, new Army() { Dot = 2, Square = 1 })
            .Move(_neighbor, _hexagon, new Army() { Dot = 1, Triangle = 4 });

        HexagonOccupancy occupancy = Occupancy.On(player, commands.Commands, _hexagon);

        occupancy.ShouldBe(new HexagonOccupancy(
            Army: new Army() { Dot = 5, Square = 2 },
            Departing: new Army() { Dot = 2, Square = 1 },
            ArrivingDots: 1,
            Compound: new Compound() { Plane = 1, Dome = 1 },
            Trainings: new Army() { Circle = 1, Dot = 1 },
            Constructions: new Compound() { Axis = 1, Cube = 1 },
            Research: true));
        occupancy.Staying.ShouldBe(new Army() { Dot = 3, Square = 1 });
    }

    [Test]
    public void On_WithoutCommandsIsTheStateAlone()
    {
        HexagonOccupancy occupancy = Occupancy.On(Player(), ImmutableDictionary<Hexagon, Command>.Empty, _hexagon);

        occupancy.ShouldBe(new HexagonOccupancy(
            Army: new Army() { Dot = 5, Square = 2 },
            Departing: Army.Empty,
            ArrivingDots: 0,
            Compound: new Compound() { Plane = 1, Dome = 1 },
            Trainings: Army.Empty,
            Constructions: Compound.Empty,
            Research: false));
    }

    [Test]
    public void On_AHexagonThePlayerHasNothingOnIsEmpty()
    {
        HexagonOccupancy occupancy = Occupancy.On(Player(), ImmutableDictionary<Hexagon, Command>.Empty, new Hexagon(5, 5));

        occupancy.ShouldBe(new HexagonOccupancy(Army.Empty, Army.Empty, 0, Compound.Empty, Army.Empty, Compound.Empty, false));
    }

    [Test]
    public void FreeDots_OfAHexagonCountTheDotsThatStayAndNoArrivingOne()
    {
        HexagonOccupancy occupancy = Hexagon(dots: 5, departingDots: 2, arrivingDots: 4, constructions: 2);

        Occupancy.FreeDots(occupancy).ShouldBe(1);
    }

    [Test]
    public void HoldsResearch_OfAHexagonCountsADotThatStaysOrArrives()
    {
        Occupancy.HoldsResearch(Hexagon(dots: 2, departingDots: 1)).ShouldBeTrue();
        Occupancy.HoldsResearch(Hexagon(dots: 2, departingDots: 2, arrivingDots: 1)).ShouldBeTrue();
        Occupancy.HoldsResearch(Hexagon(dots: 2, departingDots: 2)).ShouldBeFalse();
    }

    [Test]
    public void MovableDots_AreAllDotsThatStayWhenNothingKeepsThemBusy()
    {
        Occupancy.MovableDots(Hexagon(dots: 5, departingDots: 2)).ShouldBe(3);
    }

    [Test]
    public void MovableDots_LeaveOneDotPerConstruction()
    {
        Occupancy.MovableDots(Hexagon(dots: 5, departingDots: 1, constructions: 3)).ShouldBe(1);
    }

    [Test]
    public void MovableDots_AnArrivingDotDoesNotStandInForADotThatBuilds()
    {
        Occupancy.MovableDots(Hexagon(dots: 2, arrivingDots: 3, constructions: 2)).ShouldBe(0);
    }

    [Test]
    public void MovableDots_LeaveTheLastDotOfAResearch()
    {
        Occupancy.MovableDots(Hexagon(dots: 3, research: true)).ShouldBe(2);
    }

    [Test]
    public void MovableDots_TheLastDotOfAResearchLeavesWhenAnotherArrives()
    {
        Occupancy.MovableDots(Hexagon(dots: 3, arrivingDots: 1, research: true)).ShouldBe(3);
    }

    [Test]
    public void MovableDots_AreNeverNegative()
    {
        Occupancy.MovableDots(Hexagon(dots: 1, constructions: 3)).ShouldBe(0);
    }

    private static PlayerState Player()
    {
        return new PlayerState()
        {
            Armies = ImmutableDictionary<Hexagon, Army>.Empty.Add(_hexagon, new Army() { Dot = 5, Square = 2 }),
            Compounds = ImmutableDictionary<Hexagon, Compound>.Empty.Add(_hexagon, new Compound() { Plane = 1, Dome = 1 }),
            Trainings = ImmutableDictionary<TurnHexagon, Army>.Empty,
            Constructions = ImmutableDictionary<TurnHexagon, Compound>.Empty,
            Researches = ImmutableDictionary<Hexagon, Research>.Empty
        };
    }

    private static HexagonOccupancy Hexagon(short dots, short departingDots = 0, int arrivingDots = 0, short constructions = 0, bool research = false)
    {
        return new HexagonOccupancy(
            Army: new Army() { Dot = dots },
            Departing: new Army() { Dot = departingDots },
            ArrivingDots: arrivingDots,
            Compound: Compound.Empty,
            Trainings: Army.Empty,
            Constructions: new Compound() { Axis = constructions },
            Research: research);
    }
}
