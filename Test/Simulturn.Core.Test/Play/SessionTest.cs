using System.Collections.Immutable;
using Simulturn.Core.Engine;
using Simulturn.Core.Model;
using Simulturn.Core.Model.Commands;
using Simulturn.Core.Model.Report;
using Simulturn.Core.Model.State;
using Simulturn.Core.Model.State.Validation;
using Simulturn.Core.Play;
using Simulturn.Core.Setup;
using Simulturn.Test.Common;

namespace Simulturn.Core.Test.Play;

public sealed class SessionTest
{
    private static readonly Hexagon _player1Start = new Hexagon(-1, 0);
    private static readonly Hexagon _center = new Hexagon(0, 0);
    private static readonly Hexagon _player2Start = new Hexagon(1, 0);
    private static readonly ImmutableDictionary<Hexagon, Command> _noCommands = ImmutableDictionary<Hexagon, Command>.Empty;

    /// <summary>
    /// A map of 3 hexagons in a line. Player01 starts with 5 dots and a plane, Player02 with
    /// 10 squares that cross the whole line in one turn.
    /// </summary>
    private static readonly GameSettings _twoPlayers = WithFastSquares(TestSettings.Create(Maps.Line(-1, 1)
        .SetItem(_player1Start, Maps.Start("Player01"))
        .SetItem(_player2Start, Maps.Start("Player02", army: new Army() { Square = 10 }))));

    /// <summary>
    /// The same line with Player03 on the hexagon in the middle, so that the game goes on
    /// after the squares of Player02 have defeated Player01.
    /// </summary>
    private static readonly GameSettings _threePlayers = WithFastSquares(TestSettings.Create(Maps.Line(-1, 1)
        .SetItem(_player1Start, Maps.Start("Player01"))
        .SetItem(_center, Maps.Start("Player03"))
        .SetItem(_player2Start, Maps.Start("Player02", army: new Army() { Square = 10 }))));

    private static GameSettings WithFastSquares(GameSettings settings)
    {
        return settings with { MovementRange = new Army() { Triangle = 1, Circle = 1, Square = 2, Dot = 1 } };
    }

    private static Dictionary<Hexagon, Command> Move(Hexagon from, Hexagon to, Army army)
    {
        return new Dictionary<Hexagon, Command>()
        {
            { from, new Command() { Movements = [new MovementOrder() { Army = army, Destination = to }] } }
        };
    }

    private static GameSession Taken(SubmissionResult result)
    {
        return result.Value switch
        {
            Accepted accepted => accepted.Session,
            TurnResolved resolved => resolved.Session,
            _ => throw new ShouldAssertException($"The submission was not taken: {result}")
        };
    }

    [Test]
    public void Start_HasNoTurnsAndAwaitsEveryPlayerInSeatOrder()
    {
        GameSession session = Session.Start(_twoPlayers);

        session.Turns.ShouldBeEmpty();
        session.Pending.ByPlayer.ShouldBeEmpty();
        session.Current.State.Turn.ShouldBe((ushort)0);
        session.Current.Report.ShouldBe(TurnReport.Empty);
        session.Settings.ShouldBeSameAs(_twoPlayers);
        Session.Awaited(session).ShouldBe(["Player01", "Player02"]);
    }

    [Test]
    public void FirstSubmission_IsAcceptedAndLeavesTheTurnOpen()
    {
        GameSession start = Session.Start(_twoPlayers);

        SubmissionResult result = Session.Submit(start, "Player02", _noCommands);

        GameSession session = result.Value.ShouldBeOfType<Accepted>().Session;
        session.Current.ShouldBeSameAs(start.Current);
        session.Turns.ShouldBeEmpty();
        session.Pending.ByPlayer.Keys.ShouldBe(["Player02"]);
        Session.Awaited(session).ShouldBe(["Player01"]);
    }

    [Test]
    public void LastSubmission_ResolvesTheTurnAsTheEngineDoes()
    {
        // Arrange
        GameSession start = Session.Start(_twoPlayers);
        Dictionary<Hexagon, Command> player1 = Move(_player1Start, _center, new Army() { Dot = 2 });
        Dictionary<Hexagon, Command> player2 = Move(_player2Start, _center, new Army() { Square = 4 });
        GameSession open = Taken(Session.Submit(start, "Player01", player1));

        // Act
        SubmissionResult result = Session.Submit(open, "Player02", player2);

        // Assert: the turn is the one Game.PlayTurn gives for the same commands, and the commands are kept.
        GameSession session = result.Value.ShouldBeOfType<TurnResolved>().Session;
        TurnResult expected = Game.PlayTurn(start.Current.State, new Dictionary<string, Dictionary<Hexagon, Command>>()
        {
            { "Player01", player1 },
            { "Player02", player2 }
        }).Value.ShouldBeOfType<TurnResult>();
        session.Current.State.Turn.ShouldBe((ushort)1);
        GameStateSnapshot.Of(session.Current.State).ShouldBe(GameStateSnapshot.Of(expected.State));
        session.Current.Report.Fights.Keys.ShouldBe([_center]);
        TurnCommands turn = session.Turns.ShouldHaveSingleItem();
        turn.ByPlayer.Keys.ShouldBe(["Player01", "Player02"], ignoreOrder: true);
        turn.ByPlayer["Player01"][_player1Start].ShouldBe(player1[_player1Start]);
        turn.ByPlayer["Player02"][_player2Start].ShouldBe(player2[_player2Start]);
        session.Pending.ByPlayer.ShouldBeEmpty();
        Session.Awaited(session).ShouldBe(["Player01", "Player02"]);
    }

    [Test]
    public void SecondSubmissionOfAPlayerForTheOpenTurn_ReplacesTheFirst()
    {
        // Arrange: Player01 has submitted a move of 4 dots and the turn is still open.
        GameSession open = Taken(Session.Submit(Session.Start(_twoPlayers), "Player01", Move(_player1Start, _center, new Army() { Dot = 4 })));

        // Act: Player01 thinks again and moves 2 dots, then Player02 submits.
        SubmissionResult second = Session.Submit(open, "Player01", Move(_player1Start, _center, new Army() { Dot = 2 }));
        GameSession replaced = second.Value.ShouldBeOfType<Accepted>().Session;
        GameSession resolved = Taken(Session.Submit(replaced, "Player02", _noCommands));

        // Assert: the turn stayed open for Player02 and was resolved with the second commands only.
        replaced.Pending.ByPlayer.Keys.ShouldBe(["Player01"]);
        Session.Awaited(replaced).ShouldBe(["Player02"]);
        resolved.Current.State.PlayerStates["Player01"].Armies[_center].ShouldBe(new Army() { Dot = 2 });
        resolved.Current.State.PlayerStates["Player01"].Armies[_player1Start].ShouldBe(new Army() { Dot = 3 });
    }

    [Test]
    public void SubmissionAfterTheTurnWasResolved_CountsForTheNextTurn()
    {
        // Arrange: both players have submitted, the first turn is resolved.
        GameSession open = Taken(Session.Submit(Session.Start(_twoPlayers), "Player01", Move(_player1Start, _center, new Army() { Dot = 4 })));
        GameSession resolved = Taken(Session.Submit(open, "Player02", _noCommands));

        // Act
        SubmissionResult result = Session.Submit(resolved, "Player01", _noCommands);

        // Assert: the first turn keeps its commands, the submission is the first of the second turn.
        GameSession session = result.Value.ShouldBeOfType<Accepted>().Session;
        session.Turns.ShouldHaveSingleItem().ByPlayer["Player01"].ShouldContainKey(_player1Start);
        session.Pending.ByPlayer["Player01"].ShouldBeEmpty();
        session.Current.State.Turn.ShouldBe((ushort)1);
    }

    [Test]
    public void InvalidCommands_ComeBackAsBrokenRulesAndThePlayerMaySubmitAgain()
    {
        // Arrange: Player01 moves more dots than there are.
        GameSession start = Session.Start(_twoPlayers);

        // Act
        SubmissionResult refused = Session.Submit(start, "Player01", Move(_player1Start, _center, new Army() { Dot = 10 }));
        SubmissionResult again = Session.Submit(start, "Player01", Move(_player1Start, _center, new Army() { Dot = 2 }));

        // Assert
        refused.Value.ShouldBeOfType<BrokenRules>().Validations.ShouldHaveSingleItem().Value
            .ShouldBe(new MissingArmyForMovement("Player01", _player1Start, Unit.Dot, 10, 5));
        Session.Awaited(start).ShouldBe(["Player01", "Player02"]);
        again.Value.ShouldBeOfType<Accepted>();
    }

    [Test]
    public void SubmissionOfAnUnknownPlayer_BreaksTheRuleOfThePlayerId()
    {
        SubmissionResult result = Session.Submit(Session.Start(_twoPlayers), "Player03", _noCommands);

        result.Value.ShouldBeOfType<BrokenRules>().Validations.ShouldHaveSingleItem().Value
            .ShouldBe(new InvalidPlayerId("Player03"));
    }

    [Test]
    public void GameThatHasEnded_AwaitsNobodyAndTakesNoSubmission()
    {
        // Arrange: the squares kill the dots and destroy the plane, the only building of Player01.
        GameSession open = Taken(Session.Submit(Session.Start(_twoPlayers), "Player01", _noCommands));
        GameSession over = Taken(Session.Submit(open, "Player02", Move(_player2Start, _player1Start, new Army() { Square = 10 })));
        Standing.Of(over.Current.State).Outcome.Value.ShouldBe(new Victory("Player02"));

        // Act
        SubmissionResult result = Session.Submit(over, "Player02", _noCommands);

        // Assert
        result.Value.ShouldBeOfType<GameOver>();
        Session.Awaited(over).ShouldBeEmpty();
    }

    [Test]
    public void DefeatedPlayer_IsNotAwaitedAndTheTurnResolvesWithoutIt()
    {
        // Arrange: Player02 defeats Player01, Player03 keeps the game running.
        GameSession session = Session.Start(_threePlayers);
        session = Taken(Session.Submit(session, "Player01", _noCommands));
        session = Taken(Session.Submit(session, "Player03", _noCommands));
        session = Taken(Session.Submit(session, "Player02", Move(_player2Start, _player1Start, new Army() { Square = 10 })));
        Standing.Of(session.Current.State).DefeatedPlayerIds.ShouldBe(["Player01"]);
        Standing.Of(session.Current.State).IsGameOver.ShouldBeFalse();

        // Act
        ImmutableArray<string> awaited = Session.Awaited(session);
        SubmissionResult ofTheDefeated = Session.Submit(session, "Player01", _noCommands);
        GameSession open = Taken(Session.Submit(session, "Player02", _noCommands));
        SubmissionResult last = Session.Submit(open, "Player03", _noCommands);

        // Assert
        awaited.ShouldBe(["Player02", "Player03"]);
        ofTheDefeated.Value.ShouldBeOfType<BrokenRules>().Validations.ShouldHaveSingleItem().Value
            .ShouldBe(new PlayerDefeated("Player01"));
        GameSession resolved = last.Value.ShouldBeOfType<TurnResolved>().Session;
        resolved.Current.State.Turn.ShouldBe((ushort)2);
        resolved.Turns.Length.ShouldBe(2);
        resolved.Turns[1].ByPlayer.Keys.ShouldBe(["Player02", "Player03"], ignoreOrder: true);
    }

    [Test]
    public void View_IsTheViewOfThePlayerAndShowsNothingOfAnOpenSubmission()
    {
        // Arrange: Player02 has submitted its attack, the turn is still open.
        GameSession start = Session.Start(_twoPlayers);
        GameSession open = Taken(Session.Submit(start, "Player02", Move(_player2Start, _player1Start, new Army() { Square = 10 })));

        // Act
        PlayerGameState before = Session.View(start, "Player01");
        PlayerGameState view = Session.View(open, "Player01");

        // Assert
        view.PlayerId.ShouldBe("Player01");
        view.Turn.ShouldBe((ushort)0);
        view.PlayerState.ShouldBe(before.PlayerState);
        view.Report.ShouldBe(PlayerTurnReport.Empty);
    }
}
