using System.Collections.Immutable;
using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;
using Simulturn.Test.Common;
using Simulturn.Web.Client.Drawing;
using Simulturn.Web.Client.Map;
using Simulturn.Web.Client.Sheets;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.Test;

public sealed class OverviewTest
{
    private const string First = "Player01";
    private const string Second = "Player02";

    private static readonly Hexagon _firstStart = new(0, 0);
    private static readonly Hexagon _rich = new(1, 0);
    private static readonly Hexagon _bare = new(2, 0);
    private static readonly Hexagon _guarded = new(3, 0);
    private static readonly Hexagon _secondStart = new(4, 0);

    [Test]
    public void Of_AStartField_ShowsItsUnitsItsOwnerAndASolidBorder()
    {
        FieldChannels field = FieldOf(StartState(), _firstStart);

        field.Center.ShouldBe(new FieldNumber("5", Pen.Own));
        field.Area.ShouldBe(Pen.Own);
        field.Border.ShouldBe(new FieldBorder(Pen.Own, LineKind.Solid));
    }

    [Test]
    public void Of_TheFieldOfTheSecondSeat_IsDrawnWithTheSecondPen()
    {
        FieldChannels field = FieldOf(StartState(), _secondStart);

        field.Center.ShouldBe(new FieldNumber("5", Pen.Second));
        field.Area.ShouldBe(Pen.Second);
        field.Border.ShouldBe(new FieldBorder(Pen.Second, LineKind.Solid));
    }

    [Test]
    public void Of_AFieldWithoutUnits_ShowsItsMatterQuietInInkOnTheHighlighterOfMatter()
    {
        FieldChannels field = FieldOf(StartState(), _rich);

        field.Center.ShouldBe(new FieldNumber("7.3k", Pen.Ink, NumberWeight.Quiet, Marker.Matter));
        field.Area.ShouldBeNull();
        field.Border.ShouldBeNull();
    }

    [Test]
    public void Of_AFieldWithNothing_StaysEmpty()
    {
        FieldChannels field = FieldOf(StartState(), _bare);

        field.ShouldBe(new FieldChannels(_bare));
    }

    [Test]
    public void Of_ANeutralGuard_ShowsItsUnitsInTheNeutralPenWithoutABorder()
    {
        FieldChannels field = FieldOf(StartState(), _guarded);

        field.Center.ShouldBe(new FieldNumber("7", Pen.Neutral));
        field.Area.ShouldBe(Pen.Neutral);
        field.Border.ShouldBeNull();
    }

    [Test]
    public void Of_AFieldWithOnlyAConstruction_HasADashedBorder()
    {
        GameState state = StartState().WithPlayer(First, player => player with
        {
            Constructions = player.Constructions.Add(new TurnHexagon(3, _rich), new Compound() { Plane = 1 })
        });

        FieldOf(state, _rich).Border.ShouldBe(new FieldBorder(Pen.Own, LineKind.Dashed));
    }

    [Test]
    public void Of_AFieldWithABuildingAndAConstruction_HasASolidBorder()
    {
        GameState state = StartState().WithPlayer(First, player => player with
        {
            Constructions = player.Constructions.Add(new TurnHexagon(3, _firstStart), new Compound() { Pyramid = 1 })
        });

        FieldOf(state, _firstStart).Border.ShouldBe(new FieldBorder(Pen.Own, LineKind.Solid));
    }

    [Test]
    public void Of_AnArmyOnTheBuildingsOfAnotherPlayer_KeepsAreaAndBorderApart()
    {
        GameState state = StartState().WithPlayer(First, player => player with { Armies = player.Armies.Remove(_firstStart) });
        state = state.WithPlayer(Second, player => player with
        {
            Armies = player.Armies.Add(_firstStart, new Army() { Triangle = 3 })
        });

        FieldChannels field = FieldOf(state, _firstStart);

        field.Center.ShouldBe(new FieldNumber("3", Pen.Second));
        field.Area.ShouldBe(Pen.Second);
        field.Border.ShouldBe(new FieldBorder(Pen.Own, LineKind.Solid));
    }

    [Test]
    public void Of_TwoArmiesOnOneField_ShowsTheLargerOne()
    {
        GameState state = StartState().WithPlayer(Second, player => player with
        {
            Armies = player.Armies.Add(_firstStart, new Army() { Triangle = 9 })
        });

        FieldChannels field = FieldOf(state, _firstStart);

        field.Center.ShouldBe(new FieldNumber("9", Pen.Second));
        field.Area.ShouldBe(Pen.Second);
    }

    [Test]
    public void Of_ASheetOfTheStart_ShowsWhatTheWholeMapStartsWith()
    {
        GameState state = StartState();

        InCommon(MapView.Overview.Fields(KnownField.All(TestSheets.Last(First, state)), PlayerLabels.SeenBy(state.GameSettings, First)))
            .ShouldBe(InCommon(MapView.Overview.Fields(KnownField.All(state), PlayerLabels.Watching(state.GameSettings))));

        // What a watcher has more: it sees every field, what the units of an opponent are, and what they stand on.
        static IEnumerable<FieldChannels> InCommon(IEnumerable<FieldChannels> fields) => fields.Select(field => field with { Ring = null, Foot = null, SightLevel = SightLevel.Full });
    }

    [Test]
    public void Of_AnArmy_HasARingWithTheTrainingsAtTheEnd()
    {
        GameState state = StartState().WithPlayer(First, player => player with
        {
            Armies = player.Armies.SetItem(_firstStart, new Army() { Dot = 3, Triangle = 2, Square = 1 }),
            Trainings = player.Trainings.Add(new TurnHexagon(2, _firstStart), new Army() { Circle = 4 })
        });

        FieldRing ring = SheetFieldOf(First, _firstStart, state).Ring.ShouldNotBeNull();

        ring.Pen.ShouldBe(Pen.Own);
        ring.Parts.ShouldBe(
        [
            new RingPart(Unit.Dot, 3, LineKind.Solid),
            new RingPart(Unit.Triangle, 2, LineKind.Solid),
            new RingPart(Unit.Square, 1, LineKind.Solid),
            new RingPart(Unit.Circle, 4, LineKind.Dashed)
        ]);
    }

    [Test]
    public void Of_ATrainingWhereNobodyStands_HasARingAroundTheMatter()
    {
        GameState state = StartState().WithPlayer(First, player => player with
        {
            Trainings = player.Trainings.Add(new TurnHexagon(2, _rich), new Army() { Circle = 4 })
        });

        FieldChannels field = SheetFieldOf(First, _rich, state);

        field.Center.ShouldBe(new FieldNumber("7.3k", Pen.Ink, NumberWeight.Quiet, Marker.Matter));
        field.Area.ShouldBeNull();
        field.Ring.ShouldNotBeNull().Parts.ShouldBe([new RingPart(Unit.Circle, 4, LineKind.Dashed)]);
    }

    [Test]
    public void Of_ATrainingOnAFieldOutOfSight_IsShown()
    {
        GameState state = (StartState() with { Turn = 6 }).WithPlayer(First, player => player with
        {
            Armies = player.Armies.Clear(),
            Trainings = player.Trainings.Add(new TurnHexagon(8, _rich), new Army() { Circle = 4 })
        });

        SheetFieldOf(First, _rich, state).Ring.ShouldNotBeNull().Parts.ShouldBe([new RingPart(Unit.Circle, 4, LineKind.Dashed)]);
    }

    [Test]
    public void Of_AGuardOutOfSight_HasTheRingOfTheOneInSight()
    {
        GameState state = (StartState() with { Turn = 6 }).WithPlayer(First, player => player with { Armies = player.Armies.Clear() });

        SheetFieldOf(First, _guarded, state).Ring.ShouldNotBeNull().Parts.ShouldBe(FieldOf(state, _guarded).Ring.ShouldNotBeNull().Parts);
    }

    [Test]
    public void Of_ASheetWithAnOpponentInSight_HasNoRingSinceItsUnitsAreOnlyCounted()
    {
        GameState state = StartState()
            .WithPlayer(First, player => player with { Armies = player.Armies.Add(_guarded, new Army() { Dot = 1 }) })
            .WithPlayer(Second, player => player with { Trainings = player.Trainings.Add(new TurnHexagon(2, _secondStart), new Army() { Circle = 4 }) });

        FieldChannels field = SheetFieldOf(First, _secondStart, state);

        field.Center.ShouldBe(new FieldNumber("5", Pen.Second));
        field.Ring.ShouldBeNull();
        field.Foot.ShouldBeNull();
    }

    [Test]
    public void Of_ASheetWithAnUntouchedGuard_HasItsRing()
    {
        SheetFieldOf(First, _guarded, StartState()).Ring.ShouldNotBeNull().Parts
            .ShouldBe([new RingPart(Unit.Triangle, 4, LineKind.Solid), new RingPart(Unit.Circle, 3, LineKind.Solid)]);
    }

    [Test]
    public void Of_YourUnitsOnMatter_ShowItAtTheFoot()
    {
        GameState state = StartState().WithPlayer(First, player => player with { Armies = player.Armies.Add(_rich, new Army() { Dot = 1 }) });

        FieldChannels field = SheetFieldOf(First, _rich, state);

        field.Center.ShouldBe(new FieldNumber("1", Pen.Own));
        field.Foot.ShouldBe(new FootNumber("7.3k", Pen.Ink, Marker.Matter));
    }

    [Test]
    public void Of_YourUnitsWithoutMatter_HaveNoFoot()
    {
        GameState state = StartState().WithPlayer(First, player => player with { Armies = player.Armies.Add(_bare, new Army() { Dot = 1 }) });

        SheetFieldOf(First, _bare, state).Foot.ShouldBeNull();
    }

    [Test]
    public void Of_AFullState_ShowsTheMatterUnderEverybody()
    {
        GameState state = StartState().WithPlayer(Second, player => player with { Armies = player.Armies.Add(_rich, new Army() { Dot = 1 }) });

        FieldOf(state, _rich).Foot.ShouldNotBeNull().Text.ShouldBe("7.3k");
    }

    [Test]
    public void Of_ASheet_DrawsItsPlayerWithTheOwnPen()
    {
        FieldChannels field = SheetFieldOf(Second, _secondStart, StartState());

        field.Center.ShouldBe(new FieldNumber("5", Pen.Own));
        field.Border.ShouldBe(new FieldBorder(Pen.Own, LineKind.Solid));
    }

    [Test]
    public void Of_ASheetOfTheStart_ShowsTheUnitsOfAnOpponentOutOfSight()
    {
        FieldChannels field = SheetFieldOf(First, _secondStart, StartState());

        field.Center.ShouldBe(new FieldNumber("5", Pen.Second));
        field.Area.ShouldBe(Pen.Second);
        field.Border.ShouldBe(new FieldBorder(Pen.Second, LineKind.Solid));
    }

    [Test]
    public void Of_ALaterSheetWithAnOpponentNeverSeen_ShowsItsStartWithoutItsUnits()
    {
        GameState start = StartState();
        int matter = start.GameSettings.HexagonSettings[_secondStart].Matter;

        FieldChannels field = SheetFieldOf(First, _secondStart, start, start with { Turn = 1 });

        field.Center.ShouldBe(new FieldNumber(FieldNumber.MatterText(matter), Pen.Ink, NumberWeight.Quiet, Marker.Matter));
        field.Area.ShouldBeNull();
        field.Border.ShouldBe(new FieldBorder(Pen.Second, LineKind.Solid));
    }

    [Test]
    public void Of_ASheetWithAFieldThatWentOutOfSight_ShowsWhatWasSeenLast()
    {
        // On turn 1 a scout stands beside the opponent, on turn 4 it is gone and the opponent has grown.
        GameState scouting = (StartState() with { Turn = 1 })
            .WithPlayer(First, player => player with { Armies = player.Armies.Add(_guarded, new Army() { Dot = 1 }) })
            .WithPlayer(Second, player => player with { Armies = player.Armies.SetItem(_secondStart, new Army() { Square = 8 }) });
        GameState gone = (StartState() with { Turn = 4 })
            .WithPlayer(Second, player => player with { Armies = player.Armies.SetItem(_secondStart, new Army() { Square = 40 }) });

        SheetFieldOf(First, _secondStart, scouting, gone).Center.ShouldBe(new FieldNumber("8", Pen.Second));
    }

    [Test]
    public void Of_ASheetWithABareFieldOutOfSight_LeavesItEmpty()
    {
        GameState state = (StartState() with { Turn = 6 }).WithPlayer(First, player => player with { Armies = player.Armies.Clear() });

        SheetFieldOf(First, _bare, state).ShouldBe(new FieldChannels(_bare));
    }

    [Test]
    public void Of_ASheetWithAConstructionOfAnOpponent_DoesNotShowIt()
    {
        GameState state = StartState().WithPlayer(Second, player => player with
        {
            Constructions = player.Constructions.Add(new TurnHexagon(3, _rich), new Compound() { Plane = 1 })
        });

        SheetFieldOf(First, _rich, state).Border.ShouldBeNull();
    }

    [Test]
    public void Of_AnOrderedTraining_IsAPencilPartOfTheRing()
    {
        FieldChannels field = OrderedFieldOf(StartState(), _firstStart, new CommandsBuilder().Train(_firstStart, new Army() { Dot = 1 }));

        field.Center.ShouldBe(new FieldNumber("5", Pen.Own), "what is ordered is not there yet");
        field.Ring.ShouldNotBeNull().Parts.ShouldBe([new RingPart(Unit.Dot, 5, LineKind.Solid), new RingPart(Unit.Dot, 1, LineKind.Pencil)]);
    }

    [Test]
    public void Of_ATypeInTrainingAndOrdered_IsOnePartOfTheRing()
    {
        GameState state = StartState().WithPlayer(First, player => player with
        {
            Trainings = player.Trainings.Add(new TurnHexagon(2, _firstStart), new Army() { Circle = 2 })
        });

        OrderedFieldOf(state, _firstStart, new CommandsBuilder().Train(_firstStart, new Army() { Circle = 1 })).Ring.ShouldNotBeNull()
            .Parts.ShouldBe([new RingPart(Unit.Dot, 5, LineKind.Solid), new RingPart(Unit.Circle, 3, LineKind.Dashed)]);
    }

    [Test]
    public void Of_TheFirstBuildingOrdered_HasAPencilBorder()
    {
        GameState state = StartState().WithPlayer(First, player => player with { Armies = player.Armies.Add(_bare, new Army() { Dot = 1 }) });

        OrderedFieldOf(state, _bare, new CommandsBuilder().Construct(_bare, new Compound() { Axis = 1 }))
            .Border.ShouldBe(new FieldBorder(Pen.Own, LineKind.Pencil));
    }

    [Test]
    public void Of_ABuildingOrderedWhereYouHaveOne_KeepsTheSolidBorder()
    {
        OrderedFieldOf(StartState(), _firstStart, new CommandsBuilder().Construct(_firstStart, new Compound() { Axis = 1 }))
            .Border.ShouldBe(new FieldBorder(Pen.Own, LineKind.Solid));
    }

    [Test]
    public void Of_WhoLeaves_IsPaleOnTheRingAndTheNumberOnlyWhenEverybodyDoes()
    {
        GameState state = StartState().WithPlayer(First, player => player with { Armies = player.Armies.Add(_bare, new Army() { Dot = 1, Triangle = 2 }) });
        CommandsBuilder commands = new CommandsBuilder().Move(_bare, _rich, new Army() { Triangle = 1 });

        FieldChannels some = OrderedFieldOf(state, _bare, commands);
        FieldChannels all = OrderedFieldOf(state, _bare, commands.Move(_bare, _rich, new Army() { Dot = 1, Triangle = 1 }));

        some.Center.ShouldBe(new FieldNumber("3", Pen.Own));
        some.Ring.ShouldNotBeNull().Parts.ShouldBe([new RingPart(Unit.Dot, 1, LineKind.Solid), new RingPart(Unit.Triangle, 2, LineKind.Solid, Leaving: true)]);
        all.Center.ShouldBe(new FieldNumber("3", Pen.Own, Leaving: true));
        all.Ring.ShouldNotBeNull().Parts.ShouldAllBe(part => part.Leaving);
    }

    private static GameState StartState()
    {
        ImmutableDictionary<Hexagon, HexagonSettings> map = Maps.Line(0, 4)
            .SetItem(_firstStart, Maps.Start(First))
            .SetItem(_rich, Maps.Hexagon(7350))
            .SetItem(_guarded, Maps.Hexagon(5000).WithGuard(new Army() { Triangle = 4, Circle = 3 }))
            .SetItem(_secondStart, Maps.Start(Second));
        return new GameState(DefaultSettings.Create(map));
    }

    private static FieldChannels SheetFieldOf(string playerId, Hexagon hexagon, params GameState[] states)
    {
        return Overview.Of(KnownField.Of(TestSheets.Last(playerId, states), hexagon), PlayerLabels.SeenBy(states[0].GameSettings, playerId));
    }

    private static FieldChannels OrderedFieldOf(GameState state, Hexagon hexagon, CommandsBuilder commands)
    {
        PlayerSheet sheet = TestSheets.Last(First, state) with { Commands = commands.ToImmutable() };
        return Overview.Of(KnownField.Of(sheet, hexagon), PlayerLabels.SeenBy(state.GameSettings, First));
    }

    private static FieldChannels FieldOf(GameState state, Hexagon hexagon)
    {
        return Overview.Of(KnownField.Of(state, hexagon), PlayerLabels.Watching(state.GameSettings));
    }
}
