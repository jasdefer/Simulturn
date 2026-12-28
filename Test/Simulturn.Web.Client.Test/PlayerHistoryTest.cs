using System.Collections.Immutable;
using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;
using Simulturn.Web.Client.GameTable;
using Simulturn.Web.Client.Sheets;

namespace Simulturn.Web.Client.Test;

public sealed class PlayerHistoryTest
{
    private const string Player = "Player01";

    private static readonly GameState _start = new(DefaultSettings.Create(Maps.Line(0, 2)
        .SetItem(new Hexagon(0, 0), Maps.Start(Player))
        .SetItem(new Hexagon(2, 0), Maps.Start("Player02"))));

    private static readonly ImmutableArray<PlayerSheet> _sheets = TestSheets.Of(
        Player,
        new TurnResult(_start, TurnReport.Empty),
        Turn(1, matter: 300, used: 4, available: 10, income: 50),
        Turn(2, matter: 200, used: 9, available: 20, income: 70));

    [Test]
    public void Of_HoldsOneValuePerSheet()
    {
        PlayerState start = _start.PlayerStates[Player];

        PlayerHistory history = PlayerHistory.Of(_sheets);

        history.Matter.ShouldBe([start.Matter, 300, 200]);
        history.UsedSpace.ShouldBe([start.UsedSpace, 4, 9]);
        history.AvailableSpace.ShouldBe([start.AvailableSpace, 10, 20]);
    }

    [Test]
    public void Income_IsWhatWasHarvestedOnTheWayToTheSheet()
    {
        PlayerHistory.Of(_sheets[..1]).Income.ShouldBe([0]);
        PlayerHistory.Of(_sheets).Income.ShouldBe([0, 50, 70]);
    }

    private static TurnResult Turn(ushort turn, int matter, int used, int available, int income)
    {
        PlayerState player = _start.PlayerStates[Player] with { Matter = matter, UsedSpace = used, AvailableSpace = available };
        PlayerActivityReport activity = new()
        {
            Incomes = ImmutableDictionary<Hexagon, IncomeReport>.Empty
                .Add(new Hexagon(0, 0), new IncomeReport(Army.Empty, income - 10))
                .Add(new Hexagon(1, 0), new IncomeReport(Army.Empty, 10))
        };
        return new TurnResult(
            _start with { Turn = turn, PlayerStates = _start.PlayerStates.SetItem(Player, player) },
            TurnReport.Empty with { Activities = TurnReport.Empty.Activities.SetItem(Player, activity) });
    }
}
