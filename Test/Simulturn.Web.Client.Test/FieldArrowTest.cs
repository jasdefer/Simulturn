using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;
using Simulturn.Test.Common;
using Simulturn.Web.Client.Map;
using Simulturn.Web.Client.Sheets;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.Test;

public sealed class FieldArrowTest
{
    private const string First = "Player01";
    private const string Second = "Player02";

    private static readonly Hexagon _home = new(0, 0);
    private static readonly Hexagon _neighbor = new(1, 0);
    private static readonly GameState _state = new(DefaultSettings.Create(Maps.Line(0, 2)
        .SetItem(_home, Maps.Start(First))
        .SetItem(new Hexagon(2, 0), Maps.Start(Second))));

    [Test]
    public void All_IsOneArrowPerDestinationInThePenOfWhoGoes()
    {
        PlayerSheet sheet = TestSheets.Last(First, _state) with
        {
            Commands = new CommandsBuilder().Move(_home, _neighbor, new Army() { Dot = 2 }).ToImmutable()
        };

        FieldArrow.All(KnownField.All(sheet), PlayerLabels.SeenBy(_state.GameSettings, First))
            .ShouldBe([new FieldArrow(new FieldWay(_home, _neighbor), 2, Pen.Own)]);
    }

    [Test]
    public void All_WithoutOrders_IsNoArrow()
    {
        FieldArrow.All(KnownField.All(_state), PlayerLabels.Watching(_state.GameSettings)).ShouldBeEmpty();
    }

    [Test]
    public void SharesEdge_OnlyWithWhatLeadsTheOtherWay()
    {
        FieldWay way = new(_neighbor, _home);
        FieldWay back = new(_home, _neighbor);
        FieldWay other = new(_home, new Hexagon(0, 1));

        way.SharesEdge([way, other]).ShouldBeFalse();
        way.SharesEdge([way, other, back]).ShouldBeTrue();
        back.SharesEdge([way, other, back]).ShouldBeTrue();
        other.SharesEdge([way, other, back]).ShouldBeFalse();
    }

    [Test]
    public void IsAmong_TheSameOrderInWhateverPen()
    {
        FieldArrow arrow = new(new FieldWay(_home, _neighbor), 3, Pen.Own);

        arrow.IsAmong([arrow with { Pen = Pen.Red }]).ShouldBeTrue("a pen says only how it is looked at");
        arrow.IsAmong([arrow with { Count = 4 }]).ShouldBeFalse();
        arrow.IsAmong([arrow with { Way = new FieldWay(_neighbor, _home) }]).ShouldBeFalse();
        arrow.IsAmong([]).ShouldBeFalse();
    }
}
