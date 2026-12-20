using Simulturn.Core.Extensions;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Rules.Model.State.Validation;
using Simulturn.Core.Play;
using Simulturn.Core.Setup;
using Simulturn.Test.Common;

namespace Simulturn.Core.Test.State;

public sealed class GameTest
{
    private static readonly Hexagon _player1Start = new Hexagon(-1, 0);
    private static readonly Hexagon _center = new Hexagon(0, 0);
    private static readonly Hexagon _player2Start = new Hexagon(1, 0);

    /// <summary>
    /// A map of 3 hexagons in a line. Player01 starts with 5 dots and a plane, Player02 with
    /// 10 squares that cross the whole line in one turn.
    /// </summary>
    private static readonly GameSettings _gameSettings = TestSettings.Create(Maps.Line(-1, 1)
        .SetItem(_player1Start, Maps.Start("Player01"))
        .SetItem(_player2Start, Maps.Start("Player02", army: new Army() { Square = 10 }))) with
    {
        MovementRange = new Army() { Triangle = 1, Circle = 1, Square = 2, Dot = 1 }
    };

    private static readonly Dictionary<Hexagon, Command> _noOrders = [];

    private static Dictionary<Hexagon, Command> Move(Hexagon from, Hexagon destination, Army army)
    {
        return new() { [from] = new Command() { Movements = [new MovementOrder() { Destination = destination, Army = army }] } };
    }

    private static void ShouldBeTaken(SubmissionAnswer answer)
    {
        (answer.Value is Accepted or TurnResolved).ShouldBeTrue($"The submission was not taken: {answer}");
    }

    [Test]
    public void Start_GivesTheStartStateWithAnEmptyReportAndAwaitsEveryPlayerInSeatOrder()
    {
        Game game = Game.Start(_gameSettings);

        game.Last.State.Turn.ShouldBe((ushort)0);
        game.Last.State.PlayerIds.ShouldBe(["Player01", "Player02"], ignoreOrder: true);
        game.Last.Report.ShouldBe(TurnReport.Empty);
        game.Awaited().ShouldBe(["Player01", "Player02"]);
    }

    [Test]
    public void View_IsTheCutOfThePlayer()
    {
        Game game = Game.Start(_gameSettings);

        PlayerGameState view = game.View("Player01");

        view.PlayerId.ShouldBe("Player01");
        view.Turn.ShouldBe((ushort)0);
        view.Observations.Keys.ShouldBe(FogOfWar.GetPlayerGameState(game.Last, "Player01").Observations.Keys, ignoreOrder: true);
    }

    [Test]
    public void FirstSubmission_IsAcceptedAndLeavesTheTurnOpen()
    {
        Game game = Game.Start(_gameSettings);

        SubmissionAnswer answer = game.Submit("Player02", 0, _noOrders);

        answer.Value.ShouldBeOfType<Accepted>();
        game.Last.State.Turn.ShouldBe((ushort)0);
        game.Awaited().ShouldBe(["Player01"]);
    }

    [Test]
    public void LastSubmission_ResolvesTheTurn()
    {
        Game game = Game.Start(_gameSettings);
        ShouldBeTaken(game.Submit("Player01", 0, Move(_player1Start, _center, new Army() { Dot = 2 })));

        SubmissionAnswer answer = game.Submit("Player02", 0, _noOrders);

        answer.Value.ShouldBeOfType<TurnResolved>();
        game.Last.State.Turn.ShouldBe((ushort)1);
        game.Last.State.PlayerStates["Player01"].Armies[_center].ShouldBe(new Army() { Dot = 2 });
        game.Last.Report.Activities["Player01"].Movements.ShouldHaveSingleItem();
        game.View("Player01").Turn.ShouldBe((ushort)1);
        game.Awaited().ShouldBe(["Player01", "Player02"]);
    }

    [Test]
    public void Submit_ResolvesTheTurnLikeTurnResolution()
    {
        // Arrange
        Dictionary<string, Dictionary<Hexagon, Command>> commands = new()
        {
            ["Player01"] = Move(_player1Start, _center, new Army() { Dot = 2 }),
            ["Player02"] = Move(_player2Start, _center, new Army() { Square = 4 })
        };

        // Act
        Game game = Game.Start(_gameSettings);
        foreach (string playerId in game.Awaited())
        {
            ShouldBeTaken(game.Submit(playerId, 0, commands[playerId]));
        }

        // Assert
        GameState resolved = TurnResolution.Resolve(new GameState(_gameSettings), commands).State;
        GameStateSnapshot.Of(game.Last.State).ShouldBe(GameStateSnapshot.Of(resolved));
    }

    [Test]
    public void InvalidCommands_AreRefusedWithTheBrokenRulesAndMayBeCorrected()
    {
        // Arrange: Player02 has submitted, Player01 moves more dots than there are.
        Game game = Game.Start(_gameSettings);
        ShouldBeTaken(game.Submit("Player02", 0, _noOrders));

        // Act
        SubmissionAnswer refused = game.Submit("Player01", 0, Move(_player1Start, _center, new Army() { Dot = 10 }));
        var awaitedAfterRefusal = game.Awaited();
        SubmissionAnswer corrected = game.Submit("Player01", 0, Move(_player1Start, _center, new Army() { Dot = 5 }));

        // Assert: the refused submission leaves the turn as it was.
        refused.Value.ShouldBeOfType<Refused>().Validations.ShouldHaveSingleItem().Value
            .ShouldBe(new MissingArmyForMovement("Player01", _player1Start, Unit.Dot, 10, 5));
        awaitedAfterRefusal.ShouldBe(["Player01"]);
        corrected.Value.ShouldBeOfType<TurnResolved>();
        game.Last.State.PlayerStates["Player01"].Armies[_center].ShouldBe(new Army() { Dot = 5 });
    }

    [Test]
    public void CommandsOfAnUnknownPlayer_AreRefused()
    {
        Game game = Game.Start(_gameSettings);

        SubmissionAnswer answer = game.Submit("Player03", 0, _noOrders);

        answer.Value.ShouldBeOfType<Refused>().Validations.ShouldHaveSingleItem().Value.ShouldBe(new InvalidPlayerId("Player03"));
        game.Awaited().ShouldBe(["Player01", "Player02"]);
    }

    [Test]
    public void SecondSubmissionOfAPlayer_IsNotTaken()
    {
        // Arrange
        Game game = Game.Start(_gameSettings);
        ShouldBeTaken(game.Submit("Player01", 0, Move(_player1Start, _center, new Army() { Dot = 2 })));

        // Act
        SubmissionAnswer answer = game.Submit("Player01", 0, _noOrders);

        // Assert: the first commands are the ones that count.
        answer.Value.ShouldBe(new AlreadySubmitted("Player01"));
        ShouldBeTaken(game.Submit("Player02", 0, _noOrders));
        game.Last.State.PlayerStates["Player01"].Armies[_center].ShouldBe(new Army() { Dot = 2 });
    }

    [Test]
    public void SubmissionForAnotherTurn_IsNotTaken()
    {
        // Arrange: turn 0 is resolved, turn 1 is open.
        Game game = Game.Start(_gameSettings);
        ShouldBeTaken(game.Submit("Player01", 0, _noOrders));
        ShouldBeTaken(game.Submit("Player02", 0, _noOrders));

        // Act: a submission for turn 0 arrives late.
        SubmissionAnswer answer = game.Submit("Player01", 0, _noOrders);

        // Assert
        answer.Value.ShouldBe(new WrongTurn(0, 1));
        game.Awaited().ShouldBe(["Player01", "Player02"]);
    }

    [Test]
    public void SubmissionAfterTheGameIsOver_IsNotTaken()
    {
        // Arrange: the squares kill the dots and destroy the plane, the only building of Player01.
        Game game = Game.Start(_gameSettings);
        ShouldBeTaken(game.Submit("Player01", 0, _noOrders));
        ShouldBeTaken(game.Submit("Player02", 0, Move(_player2Start, _player1Start, new Army() { Square = 10 })));
        Standing.Of(game.Last.State).Outcome.Value.ShouldBe(new Victory("Player02"));

        // Act
        SubmissionAnswer answer = game.Submit("Player02", 1, _noOrders);

        // Assert
        answer.Value.ShouldBeOfType<GameOver>();
        game.Awaited().ShouldBeEmpty();
        game.Last.State.Turn.ShouldBe((ushort)1);
    }

    [Test]
    public void DefeatedPlayer_IsNotAwaitedAndRefusedEvenWithoutOrders()
    {
        // Arrange: a third player keeps the game running after the defeat of Player01.
        Hexagon player3Start = new Hexagon(2, 0);
        GameSettings threePlayers = TestSettings.Create(Maps.Line(-1, 2)
            .SetItem(_player1Start, Maps.Start("Player01"))
            .SetItem(_player2Start, Maps.Start("Player02", army: new Army() { Square = 10 }))
            .SetItem(player3Start, Maps.Start("Player03"))) with
        {
            MovementRange = _gameSettings.MovementRange
        };
        Game game = Game.Start(threePlayers);
        ShouldBeTaken(game.Submit("Player01", 0, _noOrders));
        ShouldBeTaken(game.Submit("Player02", 0, Move(_player2Start, _player1Start, new Army() { Square = 10 })));
        ShouldBeTaken(game.Submit("Player03", 0, _noOrders));
        Standing.Of(game.Last.State).DefeatedPlayerIds.ShouldBe(["Player01"]);

        // Act
        SubmissionAnswer answer = game.Submit("Player01", 1, _noOrders);

        // Assert
        answer.Value.ShouldBeOfType<Refused>().Validations.ShouldHaveSingleItem().Value.ShouldBe(new PlayerDefeated("Player01"));
        game.Awaited().ShouldBe(["Player02", "Player03"]);
    }

    [Test]
    public void ReplayingTheCommandsOfAGame_GivesTheSameState()
    {
        // Arrange: the settings and the commands of every turn are all a stored game needs.
        List<Dictionary<string, Dictionary<Hexagon, Command>>> turns =
        [
            DictionaryExtensions.MovementsToDictionary([("Player01", _player1Start, _center, new Army() { Dot = 2 })]),
            DictionaryExtensions.CommandsToDictionary([("Player01", _player1Start, new Command() { Training = new Army() { Dot = 1 } })]),
            DictionaryExtensions.MovementsToDictionary([("Player02", _player2Start, _center, new Army() { Square = 4 })])
        ];

        // Act
        string first = GameStateSnapshot.Of(Replay(turns));
        string second = GameStateSnapshot.Of(Replay(turns));

        // Assert
        second.ShouldBe(first);
    }

    private static GameState Replay(List<Dictionary<string, Dictionary<Hexagon, Command>>> turns)
    {
        Game game = Game.Start(_gameSettings);
        foreach (var commands in turns)
        {
            foreach (string playerId in game.Awaited())
            {
                ShouldBeTaken(game.Submit(playerId, game.Last.State.Turn, commands.GetValueOrDefault(playerId, _noOrders)));
            }
        }
        return game.Last.State;
    }
}
