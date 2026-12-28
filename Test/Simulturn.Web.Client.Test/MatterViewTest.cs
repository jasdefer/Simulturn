using System.Collections.Immutable;
using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;
using Simulturn.Test.Common;
using Simulturn.Web.Client.Drawing;
using Simulturn.Web.Client.Map;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.Test;

public sealed class MatterViewTest
{
    private const string First = "Player01";
    private const string Second = "Player02";

    private static readonly Hexagon _firstStart = new(0, 0);
    private static readonly Hexagon _rich = new(1, 0);
    private static readonly Hexagon _bare = new(2, 0);
    private static readonly Hexagon _secondStart = new(4, 0);

    [Test]
    public void Of_AFieldWithUnits_ShowsItsMatterAndNothingOfTheUnits()
    {
        GameState state = StartState().WithPlayer(First, player => player with { Armies = player.Armies.Add(_rich, new Army() { Dot = 3 }) });

        FieldChannels field = SheetFieldOf(First, _rich, state);

        field.Center.ShouldBe(new FieldNumber("8k", Pen.Ink, Marker: Marker.Matter) { MarkedShare = 1 });
        field.Area.ShouldBeNull();
        field.Ring.ShouldBeNull();
        field.Foot.ShouldBeNull();
    }

    [Test]
    public void Of_AHarvestedField_MarksTheShareThatIsLeft()
    {
        SheetFieldOf(First, _rich, WithMatter(2000)).Center.ShouldBe(new FieldNumber("2k", Pen.Ink, Marker: Marker.Matter) { MarkedShare = 0.25 });
    }

    [Test]
    public void Of_AFieldThatIsUsedUp_ShowsZeroWithoutAMarker()
    {
        FieldNumber center = SheetFieldOf(First, _rich, WithMatter(0)).Center.ShouldNotBeNull();

        center.Text.ShouldBe("0");
        center.Marker.ShouldBeNull();
    }

    [Test]
    public void Of_AFieldThatNeverHadMatter_StaysEmpty()
    {
        SheetFieldOf(First, _bare, StartState()).ShouldBe(new FieldChannels(_bare));
    }

    [Test]
    public void Of_AFieldWithBuildings_HasTheirBorder()
    {
        SheetFieldOf(First, _firstStart, StartState()).Border.ShouldBe(new FieldBorder(Pen.Own, LineKind.Solid));
    }

    [Test]
    public void Of_MatterOutOfSight_ShowsWhatWasSeenLastAndHowOldThatIs()
    {
        // On turn 1 a scout stands on the field, on turn 4 nobody sees it and it was harvested.
        GameState scouting = (WithMatter(6000) with { Turn = 1 })
            .WithPlayer(First, player => player with { Armies = player.Armies.Add(_rich, new Army() { Dot = 1 }) });
        GameState gone = (WithMatter(1000) with { Turn = 4 })
            .WithPlayer(First, player => player with { Armies = player.Armies.Clear() });

        FieldChannels field = SheetFieldOf(First, _rich, scouting, gone);

        field.Center.ShouldNotBeNull().Text.ShouldBe("6k");
        field.Age.ShouldBe(3);
    }

    [Test]
    public void Of_AFullState_ShowsTheMatterUnderEverybody()
    {
        GameState state = StartState();

        MatterView.Of(state, PlayerLabels.Watching(state.GameSettings))
            .Where(field => field.Center is not null)
            .Select(field => field.Hexagon)
            .ShouldBe(state.Hexagons.Where(hexagon => state.GameSettings.HexagonSettings[hexagon].Matter > 0));
    }

    private static GameState StartState()
    {
        ImmutableDictionary<Hexagon, HexagonSettings> map = Maps.Line(0, 4)
            .SetItem(_firstStart, Maps.Start(First))
            .SetItem(_rich, Maps.Hexagon(8000))
            .SetItem(_secondStart, Maps.Start(Second));
        return new GameState(DefaultSettings.Create(map));
    }

    private static GameState WithMatter(int matter)
    {
        GameState state = StartState();
        return state with { RemainingMatter = state.RemainingMatter.SetItem(_rich, matter) };
    }

    private static FieldChannels SheetFieldOf(string playerId, Hexagon hexagon, params GameState[] states)
    {
        return MatterView.Of(TestSheets.Last(playerId, states), PlayerLabels.SeenBy(states[0].GameSettings, playerId)).Single(field => field.Hexagon == hexagon);
    }
}
