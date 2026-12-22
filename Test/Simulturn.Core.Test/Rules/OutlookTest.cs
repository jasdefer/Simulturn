using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;
using Simulturn.Test.Common;

namespace Simulturn.Core.Test.Rules;

/// <summary>
/// <see cref="Outlook.At"/> against the turn resolution: where nobody interferes, the state it
/// gives for a turn is the state the game has in that turn.
/// </summary>
public sealed class OutlookTest
{
    private static readonly Hexagon _home = new(-1, 0);
    private static readonly Hexagon _middle = new(0, 0);
    private static readonly Dictionary<Hexagon, Command> _noOrders = [];

    /// <summary>
    /// Player01 starts on a line of 3 hexagons with a plane (10 space) and 5 dots (5 space) on
    /// 1000 matter and can research at home. An axis builds 2 turns and gives 10 space, a dot
    /// trains 1 turn and takes 1. Player02 stands still at the other end.
    /// </summary>
    private static readonly GameSettings _gameSettings = TestSettings.Create(Maps.Line(-1, 1)
        .SetItem(_home, Maps.Start("Player01").WithResearch(Upgrade.AxisSpace))
        .SetItem(new Hexagon(1, 0), Maps.Start("Player02")));

    /// <summary>
    /// An order of every kind: a construction, a training, a research and a movement.
    /// </summary>
    private static readonly Dictionary<Hexagon, Command> _orders = Command.Create(
        (_home, new Command()
        {
            Construction = new Compound() { Axis = 1 },
            Training = new Army() { Dot = 1 },
            Research = Upgrade.AxisSpace,
            Movements = [new MovementOrder() { Destination = _middle, Army = new Army() { Dot = 1 } }]
        }));

    [Test]
    public void At_GivesTheStateTheTurnResolutionLeaves_ForEveryTurnUntilAllOrdersCompleted()
    {
        // Arrange
        GameState state = StartState.Of(_gameSettings);
        PlayerGameState view = FogOfWar.GetPlayerGameState(state, "Player01");
        ushort last = (ushort)(view.Turn + 6);
        Dictionary<ushort, PlayerState> outlooks = [];
        for (ushort turn = (ushort)(view.Turn + 1); turn <= last; turn++)
        {
            outlooks[turn] = Outlook.At(view, _orders, turn);
        }

        // Act and assert: the outlook from the turn of the orders, and the one from every turn after it.
        state = state.AfterTurn(new Dictionary<string, Dictionary<Hexagon, Command>>() { { "Player01", _orders } });
        while (true)
        {
            PlayerState player = state.PlayerStates["Player01"];
            ShouldBeTheSame(outlooks[state.Turn], player, $"turn {state.Turn}, seen from the turn of the orders");
            if (state.Turn == last)
            {
                break;
            }
            PlayerState pending = Outlook.At(FogOfWar.GetPlayerGameState(state, "Player01"), _noOrders, last);
            ShouldBeTheSame(pending, outlooks[last], $"turn {last}, seen from turn {state.Turn}");
            state = state.AfterEmptyTurn();
        }
        PlayerState end = state.PlayerStates["Player01"];
        end.Trainings.ShouldBeEmpty();
        end.Constructions.ShouldBeEmpty();
        end.Researches.ShouldBeEmpty();
        end.UpgradeLevels[Upgrade.AxisSpace].ShouldBe((byte)1);
    }

    [Test]
    public void At_CountsAnOrderedBuildingFromTheTurnAfterItCompletes()
    {
        PlayerGameState view = FogOfWar.GetPlayerGameState(StartState.Of(_gameSettings), "Player01");
        Dictionary<Hexagon, Command> axisAndDot = Command.Create(
            (_home, new Command() { Construction = new Compound() { Axis = 1 }, Training = new Army() { Dot = 1 } }));
        ushort completion = Schedule.ConstructionCompletion(_gameSettings, view.Turn, Building.Axis);

        PlayerState atCompletion = Outlook.At(view, axisAndDot, completion);
        PlayerState after = Outlook.At(view, axisAndDot, (ushort)(completion + 1));

        (atCompletion.AvailableSpace - atCompletion.UsedSpace).ShouldBe(Costs.Budget(_gameSettings, view.PlayerState, axisAndDot).Space);
        (atCompletion.AvailableSpace - atCompletion.UsedSpace).ShouldBe(4);
        (after.AvailableSpace - after.UsedSpace).ShouldBe(14);
    }

    [Test]
    public void At_OfTheCurrentTurnOrAnEarlierOne_Throws()
    {
        PlayerGameState view = FogOfWar.GetPlayerGameState(StartState.Of(_gameSettings).AfterEmptyTurn(), "Player01");

        Should.Throw<ArgumentOutOfRangeException>(() => Outlook.At(view, _noOrders, view.Turn));
        Should.Throw<ArgumentOutOfRangeException>(() => Outlook.At(view, _noOrders, (ushort)(view.Turn - 1)));
    }

    private static void ShouldBeTheSame(PlayerState actual, PlayerState expected, string when)
    {
        actual.Matter.ShouldBe(expected.Matter, when);
        actual.UsedSpace.ShouldBe(expected.UsedSpace, when);
        actual.AvailableSpace.ShouldBe(expected.AvailableSpace, when);
        ShouldBeTheSame(actual.Armies, expected.Armies, when);
        ShouldBeTheSame(actual.Compounds, expected.Compounds, when);
        ShouldBeTheSame(actual.Trainings, expected.Trainings, when);
        ShouldBeTheSame(actual.Constructions, expected.Constructions, when);
        ShouldBeTheSame(actual.Researches, expected.Researches, when);
        ShouldBeTheSame(actual.UpgradeLevels, expected.UpgradeLevels, when);
    }

    private static void ShouldBeTheSame<TKey, TValue>(IReadOnlyDictionary<TKey, TValue> actual, IReadOnlyDictionary<TKey, TValue> expected, string when)
        where TKey : notnull
    {
        actual.Count.ShouldBe(expected.Count, when);
        foreach ((TKey key, TValue value) in expected)
        {
            actual.ShouldContainKey(key, when);
            actual[key].ShouldBe(value, when);
        }
    }
}
