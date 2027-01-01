using System.Collections.Immutable;
using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;
using Simulturn.Test.Common;
using Simulturn.Web.Client.GameTable;
using Simulturn.Web.Client.Sheets;

namespace Simulturn.Web.Client.Test;

public sealed class KnownFieldTest
{
    private const string First = "Player01";
    private const string Second = "Player02";

    private static readonly Hexagon _firstStart = new(0, 0);
    private static readonly Hexagon _bare = new(1, 0);
    private static readonly Hexagon _guarded = new(2, 0);
    private static readonly Hexagon _secondStart = new(3, 0);

    [Test]
    public void Of_AStartField_HoldsWhatItsPlayerStartsWith()
    {
        GameState state = StartState();

        KnownField field = FieldOf(state, _firstStart);

        FieldOwner owner = field.Owners.ShouldHaveSingleItem();
        owner.PlayerId.ShouldBe(First);
        owner.Units.ShouldBe(state.PlayerStates[First].Armies[_firstStart]);
        owner.Buildings.ShouldBe(state.PlayerStates[First].Compounds[_firstStart]);
        field.StartMatter.ShouldBe(state.GameSettings.HexagonSettings[_firstStart].Matter);
    }

    [Test]
    public void Of_ABareField_HoldsNothing()
    {
        KnownField field = FieldOf(StartState(), _bare);

        field.Owners.ShouldBeEmpty();
        field.StartMatter.ShouldBe(0);
        UnitBars.Longest(field).ShouldBe(0);
    }

    [Test]
    public void Of_AGuardedField_HoldsTheGuardAndTheMatter()
    {
        KnownField field = FieldOf(StartState(), _guarded);

        FieldOwner guard = field.Owners.ShouldHaveSingleItem();
        guard.PlayerId.ShouldBe(Neutral.Id);
        guard.Units.ShouldBe(new Army() { Triangle = 4 });
        field.Matter.ShouldBe(5000);
    }

    [Test]
    public void Of_AnArmyOnTheBuildingsOfAnotherPlayer_ShowsBothInSeatOrder()
    {
        GameState state = StartState().WithPlayer(First, player => player with { Armies = player.Armies.Remove(_firstStart).Add(_bare, new Army() { Dot = 1 }) });
        state = state.WithPlayer(Second, player => player with { Armies = player.Armies.Add(_firstStart, new Army() { Square = 3 }) });

        KnownField field = FieldOf(state, _firstStart);

        // The player has another unit beside the field, or it would not see the opponent on it.
        field.Owners.Select(owner => owner.PlayerId).ShouldBe([First, Second]);
        field.Owners[0].Units.ShouldBe(Army.Empty);
        field.Owners[1].UnitsOfUnknownType.ShouldBe(3);
        field.Owners[1].Buildings.ShouldBe(Compound.Empty);
    }

    [Test]
    public void Of_AnOpponentInSight_CountsItsUnitsAndHidesWhatIsOnItsWay()
    {
        GameState state = StartState()
            .WithPlayer(First, player => player with { Armies = player.Armies.Add(_guarded, new Army() { Dot = 1 }) })
            .WithPlayer(Second, player => player with { Trainings = player.Trainings.Add(new TurnHexagon(3, _secondStart), new Army() { Square = 2 }) });

        FieldOwner opponent = FieldOf(state, _secondStart).Owners.ShouldHaveSingleItem();

        opponent.Units.ShouldBe(Army.Empty);
        opponent.UnitsOfUnknownType.ShouldBe(state.PlayerStates[Second].Armies[_secondStart].Total);
        opponent.Buildings.ShouldBe(state.PlayerStates[Second].Compounds[_secondStart]);
        opponent.Trainings.ShouldBeEmpty();
    }

    [Test]
    public void Of_AGuardThatLostUnits_IsOnlyCounted()
    {
        GameState state = StartState();
        state = state with { NeutralArmies = state.NeutralArmies.SetItem(_guarded, new Army() { Triangle = 1 }) };
        state = state.WithPlayer(First, player => player with { Armies = player.Armies.Add(_bare, new Army() { Dot = 1 }) });

        FieldOwner guard = FieldOf(state, _guarded).Owners.ShouldHaveSingleItem();

        guard.Units.ShouldBe(Army.Empty);
        guard.UnitsOfUnknownType.ShouldBe(1);
    }

    [Test]
    public void Of_AFullState_HoldsEverythingOfEverybodyInSight()
    {
        GameState state = StartState() with { Turn = 5 };
        state = state with { NeutralArmies = state.NeutralArmies.SetItem(_guarded, new Army() { Triangle = 1 }) };
        state = state.WithPlayer(Second, player => player with { Trainings = player.Trainings.Add(new TurnHexagon(6, _secondStart), new Army() { Square = 2 }) });

        KnownField field = KnownField.Of(state, _secondStart);

        FieldOwner owner = field.Owners.ShouldHaveSingleItem();
        owner.Units.ShouldBe(state.PlayerStates[Second].Armies[_secondStart]);
        owner.UnitsInTraining.ShouldBe(new Army() { Square = 2 });
        field.Seen.Value.ShouldBe(new InSight());
        field.UnitsSeen.Value.ShouldBe(new InSight());
        KnownField.Of(state, _guarded).Owners.ShouldHaveSingleItem().Units.ShouldBe(new Army() { Triangle = 1 });
    }

    [Test]
    public void Happened_IsToldOnItsFieldByTheSheetThatShowsTheResult()
    {
        GameState start = StartState();
        DestructionReport destruction = new(_secondStart, AttackerId: First, OwnerId: Second, new Compound() { Cube = 1 });
        ImmutableArray<PlayerSheet> sheets = TestSheets.Of(
            First,
            new TurnResult(start, TurnReport.Empty),
            new TurnResult(start with { Turn = 1 }, TurnReport.Empty with { Destructions = [destruction] }),
            new TurnResult(start with { Turn = 2 }, TurnReport.Empty));

        FieldEvent happened = FieldOf(sheets[1], _secondStart).Happened.ShouldNotBeNull();

        happened.Turn.ShouldBe(1);
        happened.Destructions.ShouldBe([destruction]);
        FieldOf(sheets[1], _firstStart).Happened.ShouldBeNull();
        FieldOf(sheets[2], _secondStart).Happened.ShouldBeNull();
    }

    [Test]
    public void All_OfASheetAndOfAState_HoldsTheMapSortedByHexagonForItsViewer()
    {
        GameState state = StartState();

        ImmutableArray<KnownField> known = KnownField.All(TestSheets.Last(First, state));
        ImmutableArray<KnownField> watched = KnownField.All(state);

        known.Select(field => field.Hexagon).ShouldBe([_firstStart, _bare, _guarded, _secondStart]);
        watched.Select(field => field.Hexagon).ShouldBe([_firstStart, _bare, _guarded, _secondStart]);
        known.ShouldAllBe(field => field.Viewer.Equals(new Viewer(new SeatedPlayer(First))));
        watched.ShouldAllBe(field => field.Viewer.Equals(new Viewer(new Watcher())));
    }

    [Test]
    public void Owns_IsTrueForTheThingsOfThePlayerAlone()
    {
        Viewer player = new SeatedPlayer(First);
        Viewer watcher = new Watcher();

        player.Owns(new FieldOwner(First)).ShouldBeTrue();
        player.Owns(new FieldOwner(Second)).ShouldBeFalse();
        watcher.Owns(new FieldOwner(First)).ShouldBeFalse();
    }

    [Test]
    public void Seen_OfAFieldInSight_IsInSight()
    {
        KnownField field = FieldOf(StartState() with { Turn = 5 }, _firstStart);

        field.Seen.Value.ShouldBe(new InSight());
        field.UnitsSeen.ShouldBe(field.Seen);
        field.SightLevel.ShouldBe(SightLevel.Full);
    }

    [Test]
    public void Seen_AtTheEdgeOfTheSight_TellsTheUnitsApartFromTheRest()
    {
        GameState start = StartState();
        int distance = start.GameSettings.PartialVisibilityRange;
        distance.ShouldBeGreaterThan(start.GameSettings.VisibilityRange);

        KnownField field = FieldOf(start with { Turn = 5 }, new Hexagon((short)distance, 0));

        field.Seen.Value.ShouldBe(new InSight());
        field.UnitsSeen.Value.ShouldBe(new NeverSeen());
        field.SightLevel.ShouldBe(SightLevel.Half);
    }

    [Test]
    public void Seen_OfAFieldNeverSeen_IsNeverSeen()
    {
        GameState state = StartState() with { Turn = 5 };
        state = state.WithPlayer(First, player => player with { Armies = player.Armies.Clear() });

        KnownField field = FieldOf(state, _secondStart);

        field.Seen.Value.ShouldBe(new NeverSeen());
        field.UnitsSeen.ShouldBe(field.Seen);
        field.SightLevel.ShouldBe(SightLevel.Never);
    }

    [Test]
    public void Seen_OfAFieldOutOfSight_IsTheTurnOfTheSighting()
    {
        GameState gone = (StartState() with { Turn = 5 }).WithPlayer(First, player => player with { Armies = player.Armies.Clear() });

        KnownField field = FieldOf(TestSheets.Last(First, StartState() with { Turn = 2 }, gone), _firstStart);

        field.Seen.Value.ShouldBe(new SeenBefore(2));
        field.UnitsSeen.ShouldBe(field.Seen);
        field.SightLevel.ShouldBe(SightLevel.Before, "buildings of your own see nothing");
    }

    [Test]
    public void SightLevel_OfAFieldWhoseUnitsWereNeverSeen_FollowsFromTheRest()
    {
        // On turn 1 a dot stands two fields from the opponent, on turn 4 it is gone.
        GameState passing = (StartState() with { Turn = 1 })
            .WithPlayer(First, player => player with { Armies = player.Armies.Add(new Hexagon((short)(_secondStart.X - 2), 0), new Army() { Dot = 1 }) });

        KnownField field = FieldOf(TestSheets.Last(First, passing, StartState() with { Turn = 4 }), _secondStart);

        field.UnitsSeen.Value.ShouldBe(new NeverSeen());
        field.SightLevel.ShouldBe(SightLevel.Before);
        field.Owners.ShouldHaveSingleItem().UnitsAreFromTheStart.ShouldBeTrue("only its buildings were seen");
    }

    [Test]
    public void UnitsAreFromTheStart_OnTheFirstSheetOrOnceSeen_IsNotSo()
    {
        GameState beside = (StartState() with { Turn = 1 })
            .WithPlayer(First, player => player with { Armies = player.Armies.Add(_guarded, new Army() { Dot = 1 }) });

        FieldOf(StartState(), _secondStart).Owners.ShouldHaveSingleItem().UnitsAreFromTheStart.ShouldBeFalse("it is the start");
        FieldOf(TestSheets.Last(First, beside, StartState() with { Turn = 4 }), _secondStart).Owners.ShouldHaveSingleItem()
            .UnitsAreFromTheStart.ShouldBeFalse("it is a memory");
    }

    [Test]
    public void Holder_IsWhoeverStandsThereAndElseWhoeverBuiltThere()
    {
        // The second player stands among the buildings of the first, and nobody in its own.
        GameState state = StartState()
            .WithPlayer(First, player => player with { Armies = player.Armies.Clear() })
            .WithPlayer(Second, player => player with { Armies = ImmutableDictionary<Hexagon, Army>.Empty.Add(_firstStart, new Army() { Square = 1 }) });

        KnownField taken = KnownField.Of(state, _firstStart);
        KnownField left = KnownField.Of(state, _secondStart);

        taken.Occupant.ShouldNotBeNull().PlayerId.ShouldBe(Second);
        taken.Builder.ShouldNotBeNull().PlayerId.ShouldBe(First);
        taken.Holder.ShouldBe(taken.Occupant);
        left.Occupant.ShouldBeNull();
        left.Holder.ShouldNotBeNull().PlayerId.ShouldBe(Second);
        KnownField.Of(state, _bare).Holder.ShouldBeNull();
    }

    [Test]
    public void Holder_WithNothingButAConstruction_IsWhoeverBuilds()
    {
        GameState state = StartState().WithPlayer(First, player => player with
        {
            Constructions = player.Constructions.Add(new TurnHexagon(6, _bare), new Compound() { Cube = 1 })
        });

        FieldOf(state, _bare).Holder.ShouldNotBeNull().PlayerId.ShouldBe(First);
    }

    [Test]
    public void Occupant_WithUnitsThatAreOnlyFromTheStart_IsNobody()
    {
        // On turn 1 a dot sees the buildings of the opponent but not its units.
        GameState passing = (StartState() with { Turn = 1 })
            .WithPlayer(First, player => player with { Armies = player.Armies.Add(new Hexagon((short)(_secondStart.X - 2), 0), new Army() { Dot = 1 }) });

        KnownField field = FieldOf(TestSheets.Last(First, passing, StartState() with { Turn = 4 }), _secondStart);

        field.Occupant.ShouldBeNull();
        field.Holder.ShouldNotBeNull().PlayerId.ShouldBe(Second);
    }

    [Test]
    public void Of_PendingOrders_TellHowFarTheyAre()
    {
        // On the sheet of turn 5: done at the end of turn 6, so the sheet of turn 7 is the first to show it.
        GameState start = StartState() with { Turn = 5 };
        int duration = start.GameSettings.ConstructionDuration.Cube;
        GameState state = start.WithPlayer(First, player => player with
        {
            Constructions = player.Constructions.Add(new TurnHexagon(6, _firstStart), new Compound() { Cube = 2 })
        });

        PendingOrder<Building> construction = FieldOf(state, _firstStart).Owners[0].Constructions.ShouldHaveSingleItem();

        construction.ShouldBe(new PendingOrder<Building>(Building.Cube, 2, ReadyOn: 7, TurnsPassed: duration - 2, duration));
    }

    [Test]
    public void Of_SeveralTrainings_SortsThemByTheTurnTheyAreDone()
    {
        GameState state = StartState().WithPlayer(First, player => player with
        {
            Trainings = player.Trainings
                .Add(new TurnHexagon(2, _firstStart), new Army() { Triangle = 3 })
                .Add(new TurnHexagon(1, _firstStart), new Army() { Square = 1 })
        });

        KnownField field = FieldOf(state, _firstStart);

        field.Owners[0].Trainings.Select(training => training.Type).ShouldBe([Unit.Square, Unit.Triangle]);
        field.Owners[0].UnitsInTraining.ShouldBe(new Army() { Triangle = 3, Square = 1 });
        UnitBars.Longest(field).ShouldBe(Math.Max(3, (int)state.PlayerStates[First].Armies[_firstStart].Dot));
    }

    [Test]
    public void Of_AResearch_TakesTheDurationOfTheLevelInResearch()
    {
        GameState start = StartState();
        int duration = start.GameSettings.Upgrades[Upgrade.TriangleExponent].Levels[1].Duration;
        GameState state = start.WithPlayer(First, player => player with
        {
            UpgradeLevels = player.UpgradeLevels.SetItem(Upgrade.TriangleExponent, 1),
            Researches = player.Researches.Add(_firstStart, new Research(Upgrade.TriangleExponent, start.Turn))
        });

        PendingOrder<Upgrade>? research = FieldOf(state, _firstStart).Owners[0].Research;

        research.ShouldNotBeNull().Duration.ShouldBe(duration);
        research.TurnsPassed.ShouldBe(duration - 1);
    }


    private static GameState StartState()
    {
        ImmutableDictionary<Hexagon, HexagonSettings> map = Maps.Line(0, 3)
            .SetItem(_firstStart, Maps.Start(First))
            .SetItem(_guarded, Maps.Hexagon(5000).WithGuard(new Army() { Triangle = 4 }))
            .SetItem(_secondStart, Maps.Start(Second));
        return new GameState(DefaultSettings.Create(map));
    }

    private static KnownField FieldOf(GameState state, Hexagon hexagon) => FieldOf(TestSheets.Last(First, state), hexagon);

    private static KnownField FieldOf(PlayerSheet sheet, Hexagon hexagon)
    {
        return KnownField.Of(sheet, hexagon);
    }
}
