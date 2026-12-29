using System.Collections.Immutable;
using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Rules.Model.State.Validation;
using Simulturn.Core.Setup;
using Simulturn.Test.Common;
using Simulturn.Web.Client.GameTable;
using Simulturn.Web.Client.Map;
using Simulturn.Web.Client.Sheets;

namespace Simulturn.Web.Client.Test;

public sealed class MovingTest
{
    private const string Player = "Player01";

    // The start field with five dots, and in the middle of the map a field for the army of a test.
    private static readonly Hexagon _home = new(-2, 0);
    private static readonly Hexagon _field = new(0, 0);
    private static readonly Hexagon _right = Hexagon.Directions[0];
    private static readonly Hexagon _upperRight = Hexagon.Directions[1];
    private static readonly Hexagon _left = Hexagon.Directions[3];

    [Test]
    public void Send_AnArmyWithDots_SendsWhoFightsAndLeavesTheDots()
    {
        PlayerSheet sheet = Sent(Sheet(new Army() { Dot = 4, Triangle = 2, Square = 3 }), _right);

        ArrowsOf(sheet).ShouldBe([(_right, new Army() { Triangle = 2, Square = 3 })]);
    }

    [Test]
    public void Send_AFieldOfDots_SendsOne()
    {
        ArrowsOf(Sent(Sheet(new Army() { Dot = 4 }), _right)).ShouldBe([(_right, new Army() { Dot = 1 })]);
    }

    [Test]
    public void Send_TheSameWayAgain_TakesADotAlongEachTime()
    {
        PlayerSheet sheet = Sent(Sheet(new Army() { Dot = 2, Triangle = 1 }), _right, _right, _right);

        ArrowsOf(sheet).ShouldBe([(_right, new Army() { Dot = 2, Triangle = 1 })]);
        Moving.Send(sheet, _field, _right).ShouldBe(new Moved(sheet, null), "nobody is left to send");
    }

    [Test]
    public void Send_AnotherWay_TurnsTheArrowWithEverybodyOnIt()
    {
        PlayerSheet sheet = Sent(Sheet(new Army() { Dot = 4, Triangle = 2 }), _right, _right, _upperRight);

        ArrowsOf(sheet).ShouldBe([(_upperRight, new Army() { Dot = 1, Triangle = 2 })]);
    }

    [Test]
    public void Send_WhileSomebodyWhoFightsStillStands_IsASecondArrow()
    {
        PlayerSheet sheet = Sent(Sheet(new Army() { Dot = 1, Triangle = 3 }), _right);
        sheet = Moving.Bring(sheet, _field, Unit.Triangle, null).Sheet;

        sheet = Sent(sheet, _left);

        ArrowsOf(sheet).ShouldBe([(_right, new Army() { Triangle = 2 }), (_left, new Army() { Triangle = 1 })], ignoreOrder: true);
    }

    [Test]
    public void Send_WithTwoArrows_TurnsOneThatFightsOntoTheOther()
    {
        PlayerSheet sheet = Sent(Sheet(new Army() { Dot = 2, Triangle = 3 }), _right);
        sheet = Moving.Send(sheet, _field, _left, Unit.Dot).Sheet;

        ArrowsOf(Sent(sheet, _upperRight)).ShouldBe([(_left, new Army() { Dot = 1 }), (_upperRight, new Army() { Triangle = 3 })], ignoreOrder: true);
    }

    [Test]
    public void Send_OneType_LeavesTheOthers()
    {
        PlayerSheet sheet = Sheet(new Army() { Dot = 4, Triangle = 2, Square = 3 });

        ArrowsOf(Moving.Send(sheet, _field, _right, Unit.Square).Sheet).ShouldBe([(_right, new Army() { Square = 3 })]);
        ArrowsOf(Moving.Send(sheet, _field, _right, Unit.Dot).Sheet).ShouldBe([(_right, new Army() { Dot = 1 })]);
        Moving.Send(sheet, _field, _right, Unit.Circle).ShouldBe(new Moved(sheet, null));
    }

    [Test]
    public void Send_OneTypeThatIsOnItsWay_SendsItElsewhere()
    {
        PlayerSheet sheet = Sent(Sheet(new Army() { Triangle = 2, Square = 3 }), _right);

        ArrowsOf(Moving.Send(sheet, _field, _left, Unit.Square).Sheet)
            .ShouldBe([(_right, new Army() { Triangle = 2 }), (_left, new Army() { Square = 3 })], ignoreOrder: true);
    }

    [Test]
    public void Send_OffTheMap_LeavesTheSheetAndSaysWhy()
    {
        PlayerSheet sheet = Sheet(new Army() { Triangle = 1 }, new Hexagon(2, 0));

        Moved moved = Moving.Send(sheet, new Hexagon(2, 0), new Hexagon(3, 0));

        moved.Sheet.ShouldBeSameAs(sheet);
        moved.Refusal.ShouldNotBeNull().Value.ShouldBeOfType<MovementDestinationOffMap>();
    }

    [Test]
    public void Send_ADotThatBuilds_LeavesTheSheetAndSaysWhy()
    {
        PlayerSheet sheet = Ordering.Order(Sheet(new Army() { Dot = 1 }), _field, Building.Axis);

        Moved moved = Moving.Send(sheet, _field, _right);

        moved.Sheet.ShouldBeSameAs(sheet);
        CommandValidation refusal = moved.Refusal.ShouldNotBeNull();
        refusal.Value.ShouldBeOfType<MovementLeavesConstructionWithoutDot>();
        Moving.Sentence(refusal).ShouldBe("The dots left here build");
    }

    [Test]
    public void Send_OnceTheGameIsOver_LeavesTheSheetAsItIs()
    {
        PlayerSheet running = Sheet(new Army() { Triangle = 1 });
        PlayerSheet over = running with { View = running.View with { Standing = running.View.Standing with { Outcome = new Victory(Player) } } };

        Moving.Send(over, _field, _right).ShouldBe(new Moved(over, null));
        Moving.Tips(over, _field).ShouldBeEmpty();
    }

    [Test]
    public void Bring_ToAnArrow_TakesWhoStandsFirstAndThenFromTheOtherArrow()
    {
        PlayerSheet sheet = Sent(Sheet(new Army() { Dot = 1, Triangle = 2 }), _right);

        sheet = Moving.Bring(sheet, _field, Unit.Dot, _right).Sheet;
        ArrowsOf(sheet).ShouldBe([(_right, new Army() { Dot = 1, Triangle = 2 })]);

        sheet = Moving.Bring(sheet, _field, Unit.Triangle, _left).Sheet;
        ArrowsOf(sheet).ShouldBe([(_right, new Army() { Dot = 1, Triangle = 1 }), (_left, new Army() { Triangle = 1 })], ignoreOrder: true);
    }

    [Test]
    public void Bring_TheLastOneBack_LeavesNoCommand()
    {
        PlayerSheet sheet = Sent(Sheet(new Army() { Triangle = 1 }), _right);

        sheet = Moving.Bring(sheet, _field, Unit.Triangle, null).Sheet;

        sheet.Commands.ShouldBeEmpty();
        Moving.Bring(sheet, _field, Unit.Triangle, null).ShouldBe(new Moved(sheet, null), "everybody stays already");
    }

    [Test]
    public void TakeBack_TakesTheWholeArrowAndNoOther()
    {
        PlayerSheet sheet = Sent(Sheet(new Army() { Dot = 1, Triangle = 2 }), _right);
        sheet = Moving.Send(sheet, _field, _left, Unit.Dot).Sheet;

        Moved moved = Moving.TakeBack(sheet, _field, _right);

        ArrowsOf(moved.Sheet).ShouldBe([(_left, new Army() { Dot = 1 })]);
        Moving.TakeBack(moved.Sheet, _field, _right).ShouldBe(new Moved(moved.Sheet, null));
    }

    [Test]
    public void Destinations_AreTheNeighborsOnTheMap()
    {
        Hexagon edge = new(2, 0);

        Moving.Destinations(Sheet(new Army() { Triangle = 1 }), _field).ShouldBe(_field.Neighbors(), ignoreOrder: true);
        Moving.Destinations(Sheet(new Army() { Triangle = 1 }, edge), edge).ShouldBe(edge.Neighbors().Where(neighbor => neighbor.DistanceTo(_field) <= 2), ignoreOrder: true);
        Moving.Destinations(Sheet(new Army() { Triangle = 1 }), _right).ShouldBeEmpty("nobody stands there");
    }

    [Test]
    public void Destinations_OfOneType_AreNoneWithoutIt()
    {
        PlayerSheet sheet = Sheet(new Army() { Triangle = 1 });

        Moving.Destinations(sheet, _field, Unit.Triangle).Length.ShouldBe(6);
        Moving.Destinations(sheet, _field, Unit.Dot).ShouldBeEmpty();
    }

    [Test]
    public void Tips_AreWhereNoArrowLeadsYet()
    {
        PlayerSheet sheet = Sheet(new Army() { Triangle = 1 });

        Moving.Tips(sheet, _field).Select(tip => tip.Key).ShouldBe("KIUHNM");
        Moving.Tips(Sent(sheet, _right), _field).Select(tip => tip.Key).ShouldBe("IUHNM");
    }

    [Test]
    public void Next_AlsoStopsAtAnArmyUntilItIsSent()
    {
        // No matter, so there is nothing to train or to construct anywhere.
        PlayerSheet sheet = Sheet(new Army() { Dot = 1, Triangle = 1 }, change: player => player with { Matter = 0 });

        Ordering.Next(sheet, null).ShouldBe(_field);
        Ordering.Next(Sent(sheet, _right), null).ShouldBeNull();
    }

    private static PlayerSheet Sent(PlayerSheet sheet, params IEnumerable<Hexagon> ways)
    {
        return ways.Aggregate(sheet, (sent, way) =>
        {
            Moved moved = Moving.Send(sent, _field, way);
            moved.Refusal.ShouldBeNull();
            return moved.Sheet;
        });
    }

    private static IEnumerable<(Hexagon Destination, Army Army)> ArrowsOf(PlayerSheet sheet)
    {
        return sheet.Commands.ShouldHaveSingleItem().Value.Movements.Select(movement => (movement.Destination, movement.Army));
    }

    private static PlayerSheet Sheet(Army army, Hexagon? hexagon = null, Func<PlayerState, PlayerState>? change = null)
    {
        GameState state = new(DefaultSettings.Create(Maps.Disc(2)
            .SetItem(_home, Maps.Start(Player))
            .SetItem(new Hexagon(0, 2), Maps.Start("Player02"))));
        state = state.WithPlayer(Player, player => player with { Armies = player.Armies.Add(hexagon ?? _field, army) });
        return TestSheets.Last(Player, change is null ? state : state.WithPlayer(Player, change));
    }
}
