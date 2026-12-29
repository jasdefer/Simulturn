using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;
using Simulturn.Test.Common;
using Simulturn.Web.Client.GameTable;
using Simulturn.Web.Client.Sheets;

namespace Simulturn.Web.Client.Test;

public sealed class ToDoTest
{
    private const string Player = "Player01";

    private static readonly Hexagon _home = new(0, 0);
    private static readonly Hexagon _outpost = new(1, 0);
    private static readonly Hexagon _bare = new(2, 0);

    [Test]
    public void Fields_AreTheOnesThatCanOrderSomething()
    {
        ToDo.Fields(WithOutpost(new Army() { Dot = 1 })).ShouldBe([_home, _outpost]);
        ToDo.Fields(Sheet(player => player with { Matter = 0 })).ShouldBeEmpty();
    }

    [Test]
    public void Fields_AFieldWhoseLastDotBuilds_IsDone()
    {
        PlayerSheet sheet = WithOutpost(new Army() { Dot = 1 });

        ToDo.Fields(Ordering.Order(sheet, _outpost, Building.Axis).Sheet).ShouldBe([_home]);
    }

    [Test]
    public void Fields_AnArmyThatCanFight_IsToDoUntilSomebodyIsSent()
    {
        // No matter, so there is nothing to train or to construct anywhere.
        PlayerSheet sheet = WithOutpost(new Army() { Dot = 1, Triangle = 2 }, matter: 0);

        ToDo.Fields(sheet).ShouldBe([_outpost]);
        ToDo.Fields(Moving.Send(sheet, _outpost, _bare).Sheet).ShouldBeEmpty();
        ToDo.Fields(Moving.Bring(sheet, _outpost, Unit.Triangle, _bare).Sheet).ShouldBeEmpty("who stays does so on purpose");
        ToDo.Fields(WithOutpost(new Army() { Dot = 3 }, matter: 0)).ShouldBeEmpty("dots may stand");
    }

    [Test]
    public void Fields_OnceTheGameIsOver_AreNone()
    {
        PlayerSheet running = Sheet();

        ToDo.Fields(running with { View = running.View with { Standing = running.View.Standing with { Outcome = new Victory(Player) } } }).ShouldBeEmpty();
    }

    [Test]
    public void Next_GoesAroundTheMap()
    {
        PlayerSheet sheet = WithOutpost(new Army() { Dot = 1 });

        ToDo.Next(sheet, null).ShouldBe(_home);
        ToDo.Next(sheet, _home).ShouldBe(_outpost);
        ToDo.Next(sheet, _outpost).ShouldBe(_home);
        ToDo.Next(sheet, _bare).ShouldBe(_home, "a field with nothing to do itself");
    }

    [Test]
    public void Next_TheOnlyField_IsItself()
    {
        ToDo.Next(Sheet(), _home).ShouldBe(_home);
        ToDo.Next(Sheet(player => player with { Matter = 0 }), _home).ShouldBeNull();
    }

    private static PlayerSheet WithOutpost(Army army, int? matter = null)
    {
        return Sheet(player => player with { Armies = player.Armies.Add(_outpost, army), Matter = matter ?? player.Matter });
    }

    private static PlayerSheet Sheet(Func<PlayerState, PlayerState>? change = null)
    {
        GameState state = new(DefaultSettings.Create(Maps.Line(0, 4)
            .SetItem(_home, Maps.Start(Player))
            .SetItem(new Hexagon(4, 0), Maps.Start("Player02"))));
        return TestSheets.Last(Player, change is null ? state : state.WithPlayer(Player, change));
    }
}
