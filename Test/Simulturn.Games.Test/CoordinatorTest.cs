using Simulturn.Core.Engine;
using Simulturn.Core.Model;
using Simulturn.Core.Model.Commands;
using Simulturn.Core.Model.State;
using Simulturn.Core.Model.State.Validation;
using Simulturn.Core.Play;
using Simulturn.Core.Setup;
using Simulturn.Test.Common;

namespace Simulturn.Games.Test;

public sealed class CoordinatorTest
{
    private static readonly Hexagon _player1Start = new Hexagon(-1, 0);
    private static readonly Hexagon _center = new Hexagon(0, 0);
    private static readonly Hexagon _player2Start = new Hexagon(1, 0);
    private static readonly Dictionary<Hexagon, Command> _noOrders = [];

    /// <summary>
    /// A map of 3 hexagons in a line, Player01 and Player02 start at its ends with 5 dots and a plane.
    /// </summary>
    private static readonly GameSettings _gameSettings = TestSettings.Create(Maps.Line(-1, 1)
        .SetItem(_player1Start, Maps.Start("Player01"))
        .SetItem(_player2Start, Maps.Start("Player02")));

    private static Dictionary<Hexagon, Command> Move(Hexagon from, Hexagon destination, Army army)
    {
        return new() { [from] = new Command() { Movements = [new MovementOrder() { Destination = destination, Army = army }] } };
    }

    [Test]
    public void NewGame_ShowsEveryPlayerTheViewOfTheStart()
    {
        Coordinator coordinator = new(_gameSettings);

        PlayerGameState view = coordinator.View("Player01");

        view.PlayerId.ShouldBe("Player01");
        view.Turn.ShouldBe((ushort)0);
        view.PlayerState.Armies[_player1Start].ShouldBe(Maps.StartArmy);
        view.Observations.Keys.ShouldBe(FogOfWar.GetPlayerGameState(Game.Start(_gameSettings), "Player01").Observations.Keys, ignoreOrder: true);
        coordinator.Awaited().ShouldBe(["Player01", "Player02"]);
    }

    [Test]
    public void Submissions_AreKeptUntilTheLastOneResolvesTheTurn()
    {
        // Arrange
        Coordinator coordinator = new(_gameSettings);

        // Act
        SubmissionAnswer first = coordinator.Submit("Player01", 0, Move(_player1Start, _center, new Army() { Dot = 2 }));
        ushort turnAfterFirst = coordinator.View("Player01").Turn;
        ImmutableArray<string> awaitedAfterFirst = coordinator.Awaited();
        SubmissionAnswer second = coordinator.Submit("Player02", 0, _noOrders);

        // Assert
        first.Value.ShouldBeOfType<Accepted>();
        turnAfterFirst.ShouldBe((ushort)0);
        awaitedAfterFirst.ShouldBe(["Player02"]);
        second.Value.ShouldBeOfType<TurnResolved>();
        PlayerGameState view = coordinator.View("Player01");
        view.Turn.ShouldBe((ushort)1);
        view.Report.Activity.Movements.ShouldHaveSingleItem();
        coordinator.Awaited().ShouldBe(["Player01", "Player02"]);
    }

    [Test]
    public void SubmissionThatIsNotTaken_ChangesNothing()
    {
        // Arrange
        Coordinator coordinator = new(_gameSettings);
        coordinator.Submit("Player02", 0, _noOrders).Value.ShouldBeOfType<Accepted>();

        // Act: more dots than there are, the turn of the next view, and Player02 a second time.
        SubmissionAnswer invalid = coordinator.Submit("Player01", 0, Move(_player1Start, _center, new Army() { Dot = 10 }));
        SubmissionAnswer early = coordinator.Submit("Player01", 1, _noOrders);
        SubmissionAnswer repeated = coordinator.Submit("Player02", 0, Move(_player2Start, _center, new Army() { Dot = 1 }));

        // Assert
        invalid.Value.ShouldBeOfType<Refused>().Validations.ShouldHaveSingleItem().Value.ShouldBeOfType<MissingArmyForMovement>();
        early.Value.ShouldBe(new WrongTurn(1, 0));
        repeated.Value.ShouldBe(new AlreadySubmitted("Player02"));
        coordinator.Awaited().ShouldBe(["Player01"]);
        coordinator.Submit("Player01", 0, _noOrders).Value.ShouldBeOfType<TurnResolved>();
        coordinator.View("Player02").Report.Activity.Movements.ShouldBeEmpty();
    }

    [Test]
    public void SubmissionsAtTheSameTime_AreAllTaken()
    {
        // Arrange: four players, none can reach another.
        string[] playerIds = ["Player01", "Player02", "Player03", "Player04"];
        var map = Maps.Line(0, 30);
        for (int i = 0; i < playerIds.Length; i++)
        {
            map = map.SetItem(new Hexagon((short)(i * 10), 0), Maps.Start(playerIds[i]));
        }
        Coordinator coordinator = new(TestSettings.Create(map));

        // Act
        for (ushort turn = 0; turn < 50; turn++)
        {
            Parallel.ForEach(playerIds, playerId =>
                (coordinator.Submit(playerId, turn, _noOrders).Value is Accepted or TurnResolved).ShouldBeTrue());
        }

        // Assert
        coordinator.View("Player01").Turn.ShouldBe((ushort)50);
    }
}
