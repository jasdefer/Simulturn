using System.Collections.Immutable;
using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;
using Simulturn.Test.Common;
using Simulturn.Web.Client.GameTable;
using Simulturn.Web.Client.Sheets;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.Test;

public sealed class FieldContentsTest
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

        FieldContents contents = ContentsOf(state, _firstStart);

        FieldOwner owner = contents.Owners.ShouldHaveSingleItem();
        owner.Player.Name.ShouldBe("Player 1");
        owner.Player.Pen.ShouldBe(Pen.Own);
        owner.Units.ShouldBe(state.PlayerStates[First].Armies[_firstStart]);
        owner.Buildings.ShouldBe(state.PlayerStates[First].Compounds[_firstStart]);
        contents.StartMatter.ShouldBe(state.GameSettings.HexagonSettings[_firstStart].Matter);
    }

    [Test]
    public void Of_ABareField_HoldsNothing()
    {
        FieldContents contents = ContentsOf(StartState(), _bare);

        contents.Owners.ShouldBeEmpty();
        contents.StartMatter.ShouldBe(0);
        contents.MostUnitsOfAType.ShouldBe(0);
    }

    [Test]
    public void Of_AGuardedField_NamesTheGuardAndTheMatter()
    {
        FieldContents contents = ContentsOf(StartState(), _guarded);

        FieldOwner guard = contents.Owners.ShouldHaveSingleItem();
        guard.Player.Name.ShouldBe("Guard");
        guard.Player.Pen.ShouldBe(Pen.Neutral);
        guard.Units.ShouldBe(new Army() { Triangle = 4 });
        contents.Matter.ShouldBe(5000);
    }

    [Test]
    public void Of_AnArmyOnTheBuildingsOfAnotherPlayer_ShowsBothInSeatOrder()
    {
        GameState state = StartState().WithPlayer(First, player => player with { Armies = player.Armies.Remove(_firstStart).Add(_bare, new Army() { Dot = 1 }) });
        state = state.WithPlayer(Second, player => player with { Armies = player.Armies.Add(_firstStart, new Army() { Square = 3 }) });

        FieldContents contents = ContentsOf(state, _firstStart);

        // The player has another unit beside the field, or it would not see the opponent on it.
        contents.Owners.Select(owner => owner.Player.Pen).ShouldBe([Pen.Own, Pen.Second]);
        contents.Owners[0].Units.ShouldBe(Army.Empty);
        contents.Owners[1].UnitsOfUnknownType.ShouldBe(3);
        contents.Owners[1].Buildings.ShouldBe(Compound.Empty);
    }

    [Test]
    public void Of_AnOpponentInSight_CountsItsUnitsAndHidesWhatIsOnItsWay()
    {
        GameState state = StartState()
            .WithPlayer(First, player => player with { Armies = player.Armies.Add(_guarded, new Army() { Dot = 1 }) })
            .WithPlayer(Second, player => player with { Trainings = player.Trainings.Add(new TurnHexagon(3, _secondStart), new Army() { Square = 2 }) });

        FieldOwner opponent = ContentsOf(state, _secondStart).Owners.ShouldHaveSingleItem();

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

        FieldOwner guard = ContentsOf(state, _guarded).Owners.ShouldHaveSingleItem();

        guard.Units.ShouldBe(Army.Empty);
        guard.UnitsOfUnknownType.ShouldBe(1);
    }

    [Test]
    public void LastSeen_InSightOrOnTheStart_IsNothing()
    {
        ContentsOf(StartState() with { Turn = 5 }, _firstStart).LastSeen.ShouldBeNull();
        ContentsOf(StartState(), _secondStart).LastSeen.ShouldBeNull();
    }

    [Test]
    public void LastSeen_OfAFieldNeverSeen_HasNoTurn()
    {
        GameState state = StartState() with { Turn = 5 };
        state = state.WithPlayer(First, player => player with { Armies = player.Armies.Clear() });

        FieldContents contents = ContentsOf(state, _secondStart);

        contents.LastSeen.ShouldBe(new Sighting(null));
        contents.UnitsLastSeen.ShouldBeNull();
    }

    [Test]
    public void LastSeen_OfAFieldOutOfSight_IsTheTurnOfTheSighting()
    {
        GameState gone = (StartState() with { Turn = 5 }).WithPlayer(First, player => player with { Armies = player.Armies.Clear() });

        FieldContents contents = ContentsOf(TestSheets.Last(First, StartState() with { Turn = 2 }, gone), _firstStart);

        contents.LastSeen.ShouldBe(new Sighting(2));
        contents.UnitsLastSeen.ShouldBeNull();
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

        PendingOrder<Building> construction = ContentsOf(state, _firstStart).Owners[0].Constructions.ShouldHaveSingleItem();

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

        FieldContents contents = ContentsOf(state, _firstStart);

        contents.Owners[0].Trainings.Select(training => training.Type).ShouldBe([Unit.Square, Unit.Triangle]);
        contents.Owners[0].UnitsInTraining.ShouldBe(new Army() { Triangle = 3, Square = 1 });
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

        PendingOrder<Upgrade>? research = ContentsOf(state, _firstStart).Owners[0].Research;

        research.ShouldNotBeNull().Duration.ShouldBe(duration);
        research.TurnsPassed.ShouldBe(duration - 1);
    }

    [Test]
    public void UpgradeName_IsWrittenInWords()
    {
        UpgradeName.Of(Upgrade.TriangleStructureDamage).ShouldBe("Triangle structure damage");
    }

    private static GameState StartState()
    {
        ImmutableDictionary<Hexagon, HexagonSettings> map = Maps.Line(0, 3)
            .SetItem(_firstStart, Maps.Start(First))
            .SetItem(_guarded, Maps.Hexagon(5000).WithGuard(new Army() { Triangle = 4 }))
            .SetItem(_secondStart, Maps.Start(Second));
        return new GameState(DefaultSettings.Create(map));
    }

    private static FieldContents ContentsOf(GameState state, Hexagon hexagon) => ContentsOf(TestSheets.Last(First, state), hexagon);

    private static FieldContents ContentsOf(PlayerSheet sheet, Hexagon hexagon)
    {
        return FieldContents.Of(sheet, PlayerLabels.SeenBy(sheet.View.GameSettings, First), hexagon);
    }
}
