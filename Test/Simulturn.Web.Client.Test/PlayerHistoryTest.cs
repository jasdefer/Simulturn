using System.Collections.Immutable;
using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;
using Simulturn.Web.Client.GameTable;

namespace Simulturn.Web.Client.Test;

public sealed class PlayerHistoryTest
{
    private const string Player = "Player01";

    private static readonly GameState _start = new(DefaultSettings.Create(Maps.Line(0, 2)
        .SetItem(new Hexagon(0, 0), Maps.Start(Player))
        .SetItem(new Hexagon(2, 0), Maps.Start("Player02"))));

    private static readonly ImmutableArray<TurnResult> _turns =
    [
        new TurnResult(_start, TurnReport.Empty),
        Turn(matter: 300, used: 4, available: 10, income: 50),
        Turn(matter: 200, used: 9, available: 20, income: 70),
        Turn(matter: 100, used: 12, available: 20, income: 90)
    ];

    [Test]
    public void Of_HoldsOneValuePerSheetAndNothingAfterTheTurn()
    {
        PlayerState start = _start.PlayerStates[Player];

        PlayerHistory history = PlayerHistory.Of(_turns, 2, Player);

        history.Matter.ShouldBe([start.Matter, 300, 200]);
        history.UsedSpace.ShouldBe([start.UsedSpace, 4, 9]);
        history.AvailableSpace.ShouldBe([start.AvailableSpace, 10, 20]);
        history.LastTurn.ShouldBe(3);
    }

    [Test]
    public void Income_IsWhatWasHarvestedOnTheWayToTheSheet()
    {
        PlayerHistory.Of(_turns, 0, Player).Income.ShouldBe([0]);
        PlayerHistory.Of(_turns, 3, Player).Income.ShouldBe([0, 50, 70, 90]);
    }

    private static TurnResult Turn(int matter, int used, int available, int income)
    {
        PlayerState player = _start.PlayerStates[Player] with { Matter = matter, UsedSpace = used, AvailableSpace = available };
        PlayerActivityReport activity = new()
        {
            Incomes = ImmutableDictionary<Hexagon, IncomeReport>.Empty
                .Add(new Hexagon(0, 0), new IncomeReport(Army.Empty, income - 10))
                .Add(new Hexagon(1, 0), new IncomeReport(Army.Empty, 10))
        };
        return new TurnResult(
            _start with { PlayerStates = _start.PlayerStates.SetItem(Player, player) },
            TurnReport.Empty with { Activities = TurnReport.Empty.Activities.SetItem(Player, activity) });
    }
}
