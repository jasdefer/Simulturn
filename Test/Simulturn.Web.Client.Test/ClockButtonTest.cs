using Shouldly;
using Simulturn.Core.Play;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;
using Simulturn.Web.Client.GameTable;

namespace Simulturn.Web.Client.Test;

public sealed class ClockButtonTest
{
    private const string Player = "Player01";

    [Test]
    public void Of_TheOpenTurnOnTop_HandsItIn()
    {
        ClockButton button = ClockButton.Of(turn: 45, Last(45, new GameRunning()), handedIn: false);

        button.ShouldBe(new ClockButton("End turn", ClockPress.HandIn));
        button.IsDown.ShouldBeFalse();
    }

    [Test]
    public void Of_AnOldSheetOnTop_OnlyLeadsBackToTheOpenTurn()
    {
        ClockButton button = ClockButton.Of(turn: 12, Last(45, new GameRunning()), handedIn: false);

        button.ShouldBe(new ClockButton("Go to turn 45", ClockPress.GoToOpenTurn));
        button.IsDown.ShouldBeFalse();
    }

    /// <summary>
    /// The next turn is open right after the press, and the button counts for nothing until it is up again.
    /// </summary>
    [Test]
    [Arguments(45)]
    [Arguments(46)]
    public void Of_JustHandedIn_IsDownWhateverLiesOnTop(int turn)
    {
        ClockButton button = ClockButton.Of(turn, Last(46, new GameRunning()), handedIn: true);

        button.ShouldBe(new ClockButton("Done", ClockPress.Nothing));
        button.IsDown.ShouldBeTrue();
    }

    /// <summary>
    /// With more than two players the others play on, and the game is not over yet.
    /// </summary>
    [Test]
    public void Of_ADefeatedPlayerWhileTheGameRuns_LetsTheOthersPlayOn()
    {
        PlayerGameState last = Last(45, new GameRunning(), Player);

        ClockButton.Of(turn: 45, last, handedIn: false).ShouldBe(new ClockButton("Next turn", ClockPress.HandIn));
        ClockButton.Of(turn: 12, last, handedIn: false).ShouldBe(new ClockButton("Go to turn 45", ClockPress.GoToOpenTurn));
    }

    [Test]
    [Arguments(12, Player)]
    [Arguments(45, Player)]
    [Arguments(45, "Player02")]
    public void Of_TheGameIsOver_IsDownWhateverLiesOnTopAndWhoeverWon(int turn, string winner)
    {
        string loser = winner == Player ? "Player02" : Player;

        ClockButton button = ClockButton.Of(turn, Last(45, new Victory(winner), loser), handedIn: false);

        button.ShouldBe(new ClockButton("Game over", ClockPress.Nothing));
        button.IsDown.ShouldBeTrue();
    }

    private static PlayerGameState Last(ushort turn, GameOutcome outcome, params string[] defeated)
    {
        return Game.Start(DefaultSettings.Create(MapGeneratorOptions.Guarded)).View(Player) with
        {
            Turn = turn,
            Standing = new GameStanding() { DefeatedPlayerIds = [.. defeated], Outcome = outcome }
        };
    }
}
