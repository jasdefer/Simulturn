using System.Collections.Immutable;
using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;
using Simulturn.Test.Common;
using Simulturn.Web.Client.GameTable;
using Simulturn.Web.Client.Map;
using Simulturn.Web.Client.Sheets;
using Simulturn.Web.Client.Slips;

namespace Simulturn.Web.Client.Test;

public sealed class OrderStripTest
{
    private const string Player = "Player01";
    private const string Opponent = "Player02";

    private static readonly Hexagon _home = new(0, 0);
    private static readonly Hexagon _bare = new(1, 0);
    private static readonly Hexagon _opponentHome = new(2, 0);

    [Test]
    public void Of_EveryBuilding_StandsBelowTheUnitItTrains()
    {
        OrderStrip strip = Strip(Sheet());

        strip.Units.Select(sign => sign.What.Value).ShouldBe([Unit.Dot, Unit.Triangle, Unit.Circle, Unit.Square]);
        strip.Buildings.Select(sign => sign.What.Value).ShouldBe([Building.Plane, Building.Pyramid, Building.Dome, Building.Cube, Building.Axis]);
        foreach ((OrderSign unit, OrderSign building) in strip.Units.Zip(strip.Buildings))
        {
            building.What.Value.ShouldBe(GameSettings.TrainingBuilding((Unit)unit.What.Value!));
        }
    }

    [Test]
    public void OfKey_GivesWhatTheSignWithThatKeyOrders()
    {
        OrderStrip strip = Strip(Sheet());

        strip.Units.Select(sign => sign.Key).ShouldBe("QWER");
        strip.Buildings.Select(sign => sign.Key).ShouldBe("ASDFG");
        foreach (OrderSign sign in strip.Units.Concat(strip.Buildings))
        {
            OrderStrip.OfKey($"Key{sign.Key}").ShouldNotBeNull().Value.ShouldBe(sign.What.Value);
            // The key does nothing else on the table.
            MapViews.OfKey(char.ToLowerInvariant(sign.Key).ToString()).ShouldBeNull();
            Leafing.AfterKey(5, char.ToLowerInvariant(sign.Key).ToString(), lastTurn: 9).ShouldBe(5);
        }
    }

    [Test]
    [Arguments("KeyZ")]
    [Arguments("Digit1")]
    [Arguments("Space")]
    [Arguments("")]
    public void OfKey_AnyOtherKey_OrdersNothing(string code)
    {
        OrderStrip.OfKey(code).ShouldBeNull();
    }

    [Test]
    public void Of_AFieldWithNothingOfYours_IsNoStrip()
    {
        OrderStrip.Of(Sheet(), _bare).ShouldBeNull();
        OrderStrip.Of(Sheet(), _opponentHome).ShouldBeNull();
    }

    [Test]
    public void Of_AFieldWithOnlyFightingUnits_IsNoStrip()
    {
        PlayerSheet sheet = Sheet(player => player with { Armies = player.Armies.Add(_bare, new Army() { Triangle = 2 }) });

        OrderStrip.Of(sheet, _bare).ShouldBeNull();
    }

    [Test]
    public void Of_ALoneDot_CanBuildAndLacksEveryBuildingToTrain()
    {
        PlayerSheet sheet = Sheet(player => player with { Armies = player.Armies.Add(_bare, new Army() { Dot = 1 }) });

        OrderStrip strip = OrderStrip.Of(sheet, _bare).ShouldNotBeNull();

        strip.Buildings.ShouldAllBe(sign => sign.Refusal == null);
        strip.Units.Select(sign => sign.Lacks).ShouldBe([Building.Plane, Building.Pyramid, Building.Dome, Building.Cube]);
    }

    [Test]
    public void Sign_ThatCanBeOrdered_TellsPriceTimeAndSpace()
    {
        OrderStrip strip = Strip(Sheet());

        Told(strip, Unit.Dot).ShouldBe((null, "Dot · 1 turn · 1 space"));
        Told(strip, Building.Axis).ShouldBe((null, "Axis · 2 turns · takes a dot"));
        strip.Units[0].Price.Matter.ShouldBe(75);
        strip.Buildings[4].Price.Matter.ShouldBe(150);
    }

    [Test]
    public void Sign_WithoutItsBuilding_NamesTheBuilding()
    {
        Told(Strip(Sheet()), Unit.Triangle).ShouldBe(("no", "Triangle: needs a Pyramid here"));
    }

    [Test]
    public void Sign_WithEveryBuildingAtWork_IsBusy()
    {
        PlayerSheet sheet = Ordering.Order(Sheet(), _home, Unit.Dot);

        Told(Strip(sheet), Unit.Dot).ShouldBe(("busy", "Dot: every Plane is busy"));
    }

    [Test]
    public void Sign_WithoutTheMatter_KeepsItsPriceAndTellsWhatIsLeft()
    {
        PlayerSheet sheet = Ordering.Order(Sheet(), _home, Building.Plane);

        // 500 at the start, 350 for the first plane.
        Told(Strip(sheet), Building.Plane).ShouldBe((null, "Plane: 350 matter, 150 left"));
    }

    [Test]
    public void Sign_WithoutTheSpace_TellsWhatIsLeft()
    {
        PlayerSheet sheet = Sheet(player => player with
        {
            UsedSpace = (short)(player.AvailableSpace - 2),
            Compounds = player.Compounds.SetItem(_home, new Compound() { Pyramid = 1 })
        });

        Told(Strip(sheet), Unit.Triangle).ShouldBe(("space", "Triangle: 3 space, 2 left"));
    }

    [Test]
    public void Sign_WithEveryDotBuilding_HasNoDot()
    {
        PlayerSheet sheet = Sheet(player => player with { Armies = player.Armies.SetItem(_home, new Army() { Dot = 1 }) });

        Told(Strip(Ordering.Order(sheet, _home, Building.Axis)), Building.Axis).ShouldBe(("no dot", "Axis: no free dot here"));
    }

    [Test]
    public void Sign_TellsHowManyOfItCanBeTakenBack()
    {
        PlayerSheet sheet = Ordering.Order(Ordering.Order(Sheet(), _home, Unit.Dot), _home, Building.Axis);

        OrderStrip strip = Strip(sheet);

        strip.Units.Select(sign => sign.Ordered).ShouldBe([1, 0, 0, 0]);
        strip.Buildings.Select(sign => sign.Ordered).ShouldBe([0, 0, 0, 0, 1]);
    }

    [Test]
    public void Hint_TellsOfTheRubberOnceSomethingIsOrdered()
    {
        OrderStrip nothing = Strip(Sheet());
        OrderStrip something = Strip(Ordering.Order(Sheet(), _home, Unit.Dot));

        nothing.Hint(rubbing: false).ShouldBeEmpty();
        nothing.Hint(rubbing: true).ShouldBe("No training or construction to take back");
        something.Hint(rubbing: false).ShouldBe("Shift: take back");
        something.Hint(rubbing: true).ShouldBe("Take back: press its key or click it");
    }

    [Test]
    public void Hint_AnOrderOnAnotherField_IsNoneOfThisOne()
    {
        PlayerSheet sheet = Sheet(player => player with { Armies = player.Armies.Add(_bare, new Army() { Dot = 1 }) });

        Strip(Ordering.Order(sheet, _bare, Building.Axis)).Hint(rubbing: false).ShouldBeEmpty();
    }

    private static OrderStrip Strip(PlayerSheet sheet) => OrderStrip.Of(sheet, _home).ShouldNotBeNull();

    private static (string? Reason, string Sentence) Told(OrderStrip strip, Orderable what)
    {
        OrderSign sign = strip.Units.Concat(strip.Buildings).Single(sign => sign.What.Equals(what));
        return (sign.Reason, strip.Sentence(sign));
    }

    private static PlayerSheet Sheet(Func<PlayerState, PlayerState>? change = null)
    {
        GameState state = new(DefaultSettings.Create(Maps.Line(0, 2)
            .SetItem(_home, Maps.Start(Player))
            .SetItem(_opponentHome, Maps.Start(Opponent))));
        return TestSheets.Last(Player, change is null ? state : state.WithPlayer(Player, change));
    }
}
