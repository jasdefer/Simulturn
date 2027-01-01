using System.Collections.Immutable;
using Shouldly;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;
using Simulturn.Web.Client.GameTable;

namespace Simulturn.Web.Client.Test;

public sealed class TurnNumbersTest
{
    private const string Player = "Player01";

    private static readonly Hexagon _home = new(0, 0);

    private static readonly GameState _state = new(DefaultSettings.Create(Maps.Line(0, 2)
        .SetItem(_home, Maps.Start(Player))
        .SetItem(new Hexagon(2, 0), Maps.Start("Player02"))));

    private static readonly PlayerState _player = _state.PlayerStates[Player];

    [Test]
    public void Of_WithoutOrders_NothingChanges()
    {
        TurnNumbers numbers = Numbers(new CommandsBuilder());

        numbers.Turn.ShouldBe(_state.Turn);
        numbers.Matter.ShouldBe(_player.Matter);
        numbers.MatterAfterOrders.ShouldBe(_player.Matter);
        numbers.UsedSpace.ShouldBe(_player.UsedSpace);
        numbers.OrderedSpace.ShouldBe(0);
        numbers.AvailableSpace.ShouldBe(_player.AvailableSpace);
        numbers.NextIncome.ShouldNotBeNull().ShouldBeGreaterThan(0);
    }

    [Test]
    public void Of_WithATraining_TellsWhatItCostsAndTakesApartFromWhatIsThere()
    {
        Army training = Army.FromUnit(Unit.Dot, 2);
        OrderCost cost = Costs.Training(_state.GameSettings, training);

        TurnNumbers numbers = Numbers(new CommandsBuilder().Train(_home, training));

        numbers.Matter.ShouldBe(_player.Matter);
        numbers.MatterAfterOrders.ShouldBe(_player.Matter - cost.Matter);
        numbers.UsedSpace.ShouldBe(_player.UsedSpace);
        numbers.OrderedSpace.ShouldBe(cost.Space);
        cost.Space.ShouldBeGreaterThan(0);
    }

    [Test]
    public void NextIncome_FallsWithADotThatBuilds()
    {
        TurnNumbers idle = Numbers(new CommandsBuilder());
        TurnNumbers building = Numbers(new CommandsBuilder().Construct(_home, Compound.FromBuilding(Building.Axis, 1)));

        building.NextIncome.ShouldNotBeNull().ShouldBeLessThan(idle.NextIncome.ShouldNotBeNull());
        building.OrderedSpace.ShouldBe(0);
    }

    [Test]
    public void NextIncome_OnceTheGameIsOver_IsMissing()
    {
        PlayerGameState view = FogOfWar.GetPlayerGameState(_state, Player);
        PlayerGameState won = view with { Standing = view.Standing with { Outcome = new Victory(Player) } };

        TurnNumbers.Of(won, new CommandsBuilder().ToImmutable()).NextIncome.ShouldBeNull();
    }

    private static TurnNumbers Numbers(CommandsBuilder commands)
    {
        return TurnNumbers.Of(FogOfWar.GetPlayerGameState(_state, Player), commands.ToImmutable());
    }
}
