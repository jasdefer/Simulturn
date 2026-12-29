using System.Collections.Immutable;
using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;
using Simulturn.Test.Common;
using Simulturn.Web.Client.Sheets;

namespace Simulturn.Web.Client.Test;

public sealed class FieldOrdersTest
{
    private const string First = "Player01";
    private const string Second = "Player02";

    private static readonly Hexagon _home = new(0, 0);

    private static readonly GameState _state = new(DefaultSettings.Create(Maps.Line(0, 2)
        .SetItem(_home, Maps.Start(First).WithResearch(Upgrade.TriangleExponent))
        .SetItem(new Hexagon(2, 0), Maps.Start(Second))));

    private static readonly ImmutableDictionary<Hexagon, Command> _commands = new CommandsBuilder()
        .Construct(_home, new Compound() { Pyramid = 1 })
        .Research(_home, Upgrade.TriangleExponent)
        .ToImmutable();

    [Test]
    public void Of_IsReadyWhenTheNextSheetSaysSo()
    {
        FieldOrders orders = FieldOrders.Of(TestSheets.Last(First, _state) with { Commands = _commands }, _home);
        GameState next = _state.AfterTurn(new Dictionary<string, ImmutableDictionary<Hexagon, Command>> { [First] = _commands });

        FieldOwner later = KnownField.Of(TestSheets.Last(First, next), _home).Owners.ShouldHaveSingleItem();

        orders.Trainings.ShouldBeEmpty();
        // The same order a turn later: only the turns that have passed differ.
        orders.Constructions.ShouldBe([later.Constructions.ShouldHaveSingleItem() with { TurnsPassed = 0 }]);
        orders.Research.ShouldBe(later.Research.ShouldNotBeNull() with { TurnsPassed = 0 });
    }

    [Test]
    public void Of_AFieldWithoutACommand_IsNothing()
    {
        FieldOrders.Of(TestSheets.Last(First, _state), _home).ShouldBe(FieldOrders.None);
        FieldOrders.None.IsEmpty.ShouldBeTrue();
    }

    [Test]
    public void KnownField_CountsWhoLeavesOverAllWays()
    {
        Hexagon middle = new(1, 0);
        GameState state = _state.WithPlayer(First, player => player with { Armies = player.Armies.Add(middle, new Army() { Dot = 3 }) });
        PlayerSheet sheet = TestSheets.Last(First, state) with
        {
            Commands = new CommandsBuilder().Move(middle, _home, new Army() { Dot = 1 }).Move(middle, new Hexagon(2, 0), new Army() { Dot = 1 }).ToImmutable()
        };

        FieldOwner owner = KnownField.Of(sheet, middle).Owners.ShouldHaveSingleItem();

        owner.Orders.IsEmpty.ShouldBeFalse();
        owner.Orders.Movements.Length.ShouldBe(2);
        owner.UnitsLeaving.ShouldBe(new Army() { Dot = 2 });
        owner.Units.ShouldBe(new Army() { Dot = 3 }, "they are still there");
    }

    [Test]
    public void KnownField_GivesTheOrdersToTheirPlayerOnly()
    {
        ImmutableDictionary<Hexagon, Command> commands = new CommandsBuilder()
            .Train(_home, new Army() { Dot = 1 })
            .Construct(_home, new Compound() { Axis = 1 })
            .ToImmutable();
        GameState state = _state
            .WithPlayer(First, player => player with { Trainings = player.Trainings.Add(new TurnHexagon(2, _home), new Army() { Dot = 1 }) })
            .WithPlayer(Second, player => player with { Armies = player.Armies.Add(_home, new Army() { Dot = 1 }) });
        PlayerSheet sheet = TestSheets.Last(First, state) with { Commands = commands };
        KnownField field = KnownField.Of(sheet, _home);

        FieldOwner you = field.Owners.Single(owner => owner.PlayerId == First);
        FieldOwner opponent = field.Owners.Single(owner => owner.PlayerId == Second);

        you.UnitsInTraining.ShouldBe(new Army() { Dot = 1 }, "what is ordered is not in training yet");
        you.UnitsComing.ShouldBe(new Army() { Dot = 2 });
        you.BuildingsComing.ShouldBe(new Compound() { Axis = 1 });
        opponent.Orders.ShouldBe(FieldOrders.None);
        opponent.UnitsComing.ShouldBe(Army.Empty);
        opponent.BuildingsComing.ShouldBe(Compound.Empty);
    }
}
