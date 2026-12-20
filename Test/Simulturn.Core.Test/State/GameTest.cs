using Simulturn.Core.Extensions;
using Simulturn.Core.Engine;
using Simulturn.Core.Model;
using Simulturn.Core.Model.Commands;
using Simulturn.Core.Model.Report;
using Simulturn.Core.Model.State;
using Simulturn.Core.Model.State.Validation;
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

    private static OpenTurn Taken(SubmissionResult submission)
    {
        (submission.Answer.Value is Accepted or TurnResolved).ShouldBeTrue($"The submission was not taken: {submission.Answer}");
        return submission.Turn;
    }

    /// <summary>
    /// The squares kill the dots and destroy the plane, the only building of Player01.
    /// </summary>
    private static OpenTurn Raided(GameSettings settings)
    {
        OpenTurn open = Game.Open(Game.Start(settings));
        open = Taken(Game.Submit(open, "Player01", 0, _noOrders));
        return Taken(Game.Submit(open, "Player02", 0, Move(_player2Start, _player1Start, new Army() { Square = 10 })));
    }

    [Test]
    public void Start_GivesTheStartStateWithAnEmptyReport()
    {
        TurnResult start = Game.Start(_gameSettings);

        start.State.Turn.ShouldBe((ushort)0);
        start.State.PlayerIds.ShouldBe(["Player01", "Player02"], ignoreOrder: true);
        start.Report.ShouldBe(TurnReport.Empty);
    }

    [Test]
    public void OpenTurn_AwaitsEveryPlayerInSeatOrder()
    {
        OpenTurn open = Game.Open(Game.Start(_gameSettings));

        open.Submissions.ShouldBeEmpty();
        Game.Awaited(open).ShouldBe(["Player01", "Player02"]);
    }

    [Test]
    public void FirstSubmission_IsAcceptedAndLeavesTheTurnOpen()
    {
        OpenTurn open = Game.Open(Game.Start(_gameSettings));

        SubmissionResult submission = Game.Submit(open, "Player02", 0, _noOrders);

        submission.Answer.Value.ShouldBeOfType<Accepted>();
        submission.Turn.State.Turn.ShouldBe((ushort)0);
        Game.Awaited(submission.Turn).ShouldBe(["Player01"]);
        Game.Awaited(open).ShouldBe(["Player01", "Player02"], "The turn submitted to is a value and does not change.");
    }

    [Test]
    public void LastSubmission_ResolvesTheTurn()
    {
        OpenTurn open = Game.Open(Game.Start(_gameSettings));
        open = Taken(Game.Submit(open, "Player01", 0, Move(_player1Start, _center, new Army() { Dot = 2 })));

        SubmissionResult submission = Game.Submit(open, "Player02", 0, _noOrders);

        submission.Answer.Value.ShouldBeOfType<TurnResolved>();
        TurnResult result = submission.Turn.Last;
        result.State.Turn.ShouldBe((ushort)1);
        result.State.PlayerStates["Player01"].Armies[_center].ShouldBe(new Army() { Dot = 2 });
        result.Report.Activities["Player01"].Movements.ShouldHaveSingleItem();
        submission.Turn.Submissions.ShouldBeEmpty();
        Game.Awaited(submission.Turn).ShouldBe(["Player01", "Player02"]);
    }

    [Test]
    public void Submit_ResolvesTheTurnLikeTurnResolution()
    {
        // Arrange
        GameState start = Game.Start(_gameSettings).State;
        Dictionary<string, Dictionary<Hexagon, Command>> commands = new()
        {
            ["Player01"] = Move(_player1Start, _center, new Army() { Dot = 2 }),
            ["Player02"] = Move(_player2Start, _center, new Army() { Square = 4 })
        };

        // Act
        OpenTurn open = Game.Open(Game.Start(_gameSettings));
        foreach (string playerId in Game.Awaited(open))
        {
            open = Taken(Game.Submit(open, playerId, 0, commands[playerId]));
        }

        // Assert
        GameStateSnapshot.Of(open.State).ShouldBe(GameStateSnapshot.Of(TurnResolution.Resolve(start, commands).State));
    }

    [Test]
    public void InvalidCommands_AreRefusedWithTheBrokenRulesAndMayBeCorrected()
    {
        // Arrange: Player02 has submitted, Player01 moves more dots than there are.
        OpenTurn open = Game.Open(Game.Start(_gameSettings));
        open = Taken(Game.Submit(open, "Player02", 0, _noOrders));

        // Act
        SubmissionResult refused = Game.Submit(open, "Player01", 0, Move(_player1Start, _center, new Army() { Dot = 10 }));
        SubmissionResult corrected = Game.Submit(refused.Turn, "Player01", 0, Move(_player1Start, _center, new Army() { Dot = 5 }));

        // Assert: the refused submission leaves the turn as it was.
        refused.Answer.Value.ShouldBeOfType<Refused>().Validations.ShouldHaveSingleItem().Value
            .ShouldBe(new MissingArmyForMovement("Player01", _player1Start, Unit.Dot, 10, 5));
        refused.Turn.ShouldBeSameAs(open);
        corrected.Answer.Value.ShouldBeOfType<TurnResolved>();
    }

    [Test]
    public void CommandsOfAnUnknownPlayer_AreRefused()
    {
        OpenTurn open = Game.Open(Game.Start(_gameSettings));

        SubmissionResult submission = Game.Submit(open, "Player03", 0, _noOrders);

        submission.Answer.Value.ShouldBeOfType<Refused>().Validations.ShouldHaveSingleItem().Value.ShouldBe(new InvalidPlayerId("Player03"));
        submission.Turn.ShouldBeSameAs(open);
    }

    [Test]
    public void SecondSubmissionOfAPlayer_IsNotTaken()
    {
        OpenTurn open = Game.Open(Game.Start(_gameSettings));
        open = Taken(Game.Submit(open, "Player01", 0, Move(_player1Start, _center, new Army() { Dot = 2 })));

        SubmissionResult submission = Game.Submit(open, "Player01", 0, _noOrders);

        submission.Answer.Value.ShouldBe(new AlreadySubmitted("Player01"));
        submission.Turn.ShouldBeSameAs(open);
    }

    [Test]
    public void SubmissionForAnotherTurn_IsNotTaken()
    {
        // Arrange: turn 0 is resolved, turn 1 is open.
        OpenTurn open = Game.Open(Game.Start(_gameSettings));
        open = Taken(Game.Submit(open, "Player01", 0, _noOrders));
        open = Taken(Game.Submit(open, "Player02", 0, _noOrders));

        // Act: a submission for turn 0 arrives late.
        SubmissionResult submission = Game.Submit(open, "Player01", 0, _noOrders);

        // Assert
        submission.Answer.Value.ShouldBe(new WrongTurn(0, 1));
        submission.Turn.ShouldBeSameAs(open);
    }

    [Test]
    public void SubmissionAfterTheGameIsOver_IsNotTaken()
    {
        OpenTurn open = Raided(_gameSettings);
        Standing.Of(open.State).Outcome.Value.ShouldBe(new Victory("Player02"));

        SubmissionResult submission = Game.Submit(open, "Player02", open.State.Turn, _noOrders);

        submission.Answer.Value.ShouldBeOfType<GameOver>();
        submission.Turn.ShouldBeSameAs(open);
        Game.Awaited(open).ShouldBeEmpty();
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
        OpenTurn open = Game.Open(Game.Start(threePlayers));
        open = Taken(Game.Submit(open, "Player01", 0, _noOrders));
        open = Taken(Game.Submit(open, "Player02", 0, Move(_player2Start, _player1Start, new Army() { Square = 10 })));
        open = Taken(Game.Submit(open, "Player03", 0, _noOrders));
        Standing.Of(open.State).DefeatedPlayerIds.ShouldBe(["Player01"]);

        // Act
        SubmissionResult submission = Game.Submit(open, "Player01", 1, _noOrders);

        // Assert
        Game.Awaited(open).ShouldBe(["Player02", "Player03"]);
        submission.Answer.Value.ShouldBeOfType<Refused>().Validations.ShouldHaveSingleItem().Value.ShouldBe(new PlayerDefeated("Player01"));
        submission.Turn.ShouldBeSameAs(open);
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
        OpenTurn open = Game.Open(Game.Start(_gameSettings));
        foreach (var commands in turns)
        {
            foreach (string playerId in Game.Awaited(open))
            {
                open = Taken(Game.Submit(open, playerId, open.State.Turn, commands.GetValueOrDefault(playerId, _noOrders)));
            }
        }
        return open.State;
    }
}
