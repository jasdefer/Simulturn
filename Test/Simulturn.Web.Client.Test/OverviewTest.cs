using System.Collections.Immutable;
using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;
using Simulturn.Web.Client.Map;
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
        field.Area.ShouldNotBeNull().Value.ShouldBe(new Wash(Pen.Own));
        field.Border.ShouldBe(new FieldBorder(Pen.Own, LineKind.Solid));
    }

    [Test]
    public void Of_TheFieldOfTheSecondSeat_IsDrawnWithTheSecondPen()
    {
        FieldChannels field = FieldOf(StartState(), _secondStart);

        field.Center.ShouldBe(new FieldNumber("5", Pen.Second));
        field.Area.ShouldNotBeNull().Value.ShouldBe(new Wash(Pen.Second));
        field.Border.ShouldBe(new FieldBorder(Pen.Second, LineKind.Solid));
    }

    [Test]
    public void Of_AFieldWithoutUnits_ShowsItsMatterInInkOnTheHighlighterOfMatter()
    {
        FieldChannels field = FieldOf(StartState(), _rich);

        field.Center.ShouldBe(new FieldNumber("7.3k", Pen.Ink));
        field.Area.ShouldNotBeNull().Value.ShouldBe(new MatterMarker());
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
        field.Area.ShouldNotBeNull().Value.ShouldBe(new Wash(Pen.Neutral));
        field.Border.ShouldBeNull();
    }

    [Test]
    public void Of_AFieldWithOnlyAConstruction_HasADashedBorder()
    {
        GameState state = With(StartState(), First, player => player with
        {
            Constructions = player.Constructions.Add(new TurnHexagon(3, _rich), new Compound() { Plane = 1 })
        });

        FieldOf(state, _rich).Border.ShouldBe(new FieldBorder(Pen.Own, LineKind.Dashed));
    }

    [Test]
    public void Of_AFieldWithABuildingAndAConstruction_HasASolidBorder()
    {
        GameState state = With(StartState(), First, player => player with
        {
            Constructions = player.Constructions.Add(new TurnHexagon(3, _firstStart), new Compound() { Pyramid = 1 })
        });

        FieldOf(state, _firstStart).Border.ShouldBe(new FieldBorder(Pen.Own, LineKind.Solid));
    }

    [Test]
    public void Of_AnArmyOnTheBuildingsOfAnotherPlayer_KeepsAreaAndBorderApart()
    {
        GameState state = With(StartState(), First, player => player with { Armies = player.Armies.Remove(_firstStart) });
        state = With(state, Second, player => player with
        {
            Armies = player.Armies.Add(_firstStart, new Army() { Triangle = 3 })
        });

        FieldChannels field = FieldOf(state, _firstStart);

        field.Center.ShouldBe(new FieldNumber("3", Pen.Second));
        field.Area.ShouldNotBeNull().Value.ShouldBe(new Wash(Pen.Second));
        field.Border.ShouldBe(new FieldBorder(Pen.Own, LineKind.Solid));
    }

    [Test]
    public void Of_TwoArmiesOnOneField_ShowsTheLargerOne()
    {
        GameState state = With(StartState(), Second, player => player with
        {
            Armies = player.Armies.Add(_firstStart, new Army() { Triangle = 9 })
        });

        FieldChannels field = FieldOf(state, _firstStart);

        field.Center.ShouldBe(new FieldNumber("9", Pen.Second));
        field.Area.ShouldNotBeNull().Value.ShouldBe(new Wash(Pen.Second));
    }

    [Test]
    public void Of_GivesTheFieldsSortedByHexagon()
    {
        GameState state = StartState();

        Overview.Of(state, Pens.Watching(state.GameSettings))
            .Select(field => field.Hexagon)
            .ShouldBe([_firstStart, _rich, _bare, _guarded, _secondStart]);
    }

    [Test]
    [Arguments(1, "1")]
    [Arguments(999, "999")]
    [Arguments(1000, "1k")]
    [Arguments(1099, "1k")]
    [Arguments(7350, "7.3k")]
    [Arguments(9999, "9.9k")]
    [Arguments(10000, "10k")]
    [Arguments(12999, "12k")]
    public void MatterText_IsShortAndNeverShowsMoreThanThereIs(int matter, string expected)
    {
        Overview.MatterText(matter).ShouldBe(expected);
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

    private static GameState With(GameState state, string playerId, Func<PlayerState, PlayerState> change)
    {
        return state with { PlayerStates = state.PlayerStates.SetItem(playerId, change(state.PlayerStates[playerId])) };
    }

    private static FieldChannels FieldOf(GameState state, Hexagon hexagon)
    {
        return Overview.Of(state, Pens.Watching(state.GameSettings)).Single(field => field.Hexagon == hexagon);
    }
}
