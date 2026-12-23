using System.Collections.Immutable;
using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;
using Simulturn.Web.Client.GameTable;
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
        owner.Name.ShouldBe("Player 1");
        owner.Pen.ShouldBe(Pen.Own);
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
        guard.Name.ShouldBe("Guard");
        guard.Pen.ShouldBe(Pen.Neutral);
        guard.Units.ShouldBe(new Army() { Triangle = 4 });
        contents.Matter.ShouldBe(5000);
    }

    [Test]
    public void Of_AnArmyOnTheBuildingsOfAnotherPlayer_ShowsBothInSeatOrder()
    {
        GameState state = With(StartState(), First, player => player with { Armies = player.Armies.Remove(_firstStart) });
        state = With(state, Second, player => player with { Armies = player.Armies.Add(_firstStart, new Army() { Square = 3 }) });

        FieldContents contents = ContentsOf(state, _firstStart);

        contents.Owners.Select(owner => owner.Pen).ShouldBe([Pen.Own, Pen.Second]);
        contents.Owners[0].Units.ShouldBe(Army.Empty);
        contents.Owners[1].Units.ShouldBe(new Army() { Square = 3 });
        contents.Owners[1].Buildings.ShouldBe(Compound.Empty);
    }

    [Test]
    public void Of_PendingOrders_TellHowFarTheyAre()
    {
        // On the sheet of turn 5: done at the end of turn 6, so the sheet of turn 7 is the first to show it.
        GameState start = StartState() with { Turn = 5 };
        int duration = start.GameSettings.ConstructionDuration.Cube;
        GameState state = With(start, First, player => player with
        {
            Constructions = player.Constructions.Add(new TurnHexagon(6, _firstStart), new Compound() { Cube = 2 })
        });

        PendingOrder<Building> construction = ContentsOf(state, _firstStart).Owners[0].Constructions.ShouldHaveSingleItem();

        construction.ShouldBe(new PendingOrder<Building>(Building.Cube, 2, ReadyOn: 7, TurnsPassed: duration - 2, duration));
    }

    [Test]
    public void Of_SeveralTrainings_SortsThemByTheTurnTheyAreDone()
    {
        GameState state = With(StartState(), First, player => player with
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
        GameState state = With(start, First, player => player with
        {
            UpgradeLevels = player.UpgradeLevels.SetItem(Upgrade.TriangleExponent, 1),
            Researches = player.Researches.Add(_firstStart, new Research(Upgrade.TriangleExponent, start.Turn))
        });

        PendingOrder<Upgrade>? research = ContentsOf(state, _firstStart).Owners[0].Research;

        research.ShouldNotBeNull().Duration.ShouldBe(duration);
        research.TurnsPassed.ShouldBe(duration - 1);
    }

    [Test]
    public void OwnerName_CountsThePlayersInSeatOrderAndNamesTheGuard()
    {
        GameSettings settings = StartState().GameSettings;

        OwnerName.Of(settings, First).ShouldBe("Player 1");
        OwnerName.Of(settings, Second).ShouldBe("Player 2");
        OwnerName.Of(settings, Neutral.Id).ShouldBe("Guard");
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

    private static GameState With(GameState state, string playerId, Func<PlayerState, PlayerState> change)
    {
        return state with { PlayerStates = state.PlayerStates.SetItem(playerId, change(state.PlayerStates[playerId])) };
    }

    private static FieldContents ContentsOf(GameState state, Hexagon hexagon)
    {
        return FieldContents.Of(state, Pens.Watching(state.GameSettings), hexagon);
    }
}
