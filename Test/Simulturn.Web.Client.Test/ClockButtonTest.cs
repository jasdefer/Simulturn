using Shouldly;
using Simulturn.Web.Client.GameTable;

namespace Simulturn.Web.Client.Test;

public sealed class ClockButtonTest
{
    [Test]
    public void Of_TheOpenTurnOnTop_HandsItIn()
    {
        ClockButton button = ClockButton.Of(turn: 45, lastTurn: 45, takesOrders: true, handedIn: false);

        button.ShouldBe(new ClockButton("End turn", ClockPress.HandIn));
        button.IsDown.ShouldBeFalse();
    }

    [Test]
    public void Of_AnOldSheetOnTop_OnlyLeadsBackToTheOpenTurn()
    {
        ClockButton button = ClockButton.Of(turn: 12, lastTurn: 45, takesOrders: true, handedIn: false);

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
        ClockButton button = ClockButton.Of(turn, lastTurn: 46, takesOrders: true, handedIn: true);

        button.ShouldBe(new ClockButton("Done", ClockPress.Nothing));
        button.IsDown.ShouldBeTrue();
    }

    [Test]
    [Arguments(12)]
    [Arguments(45)]
    public void Of_TheGameIsOver_IsDownWhateverLiesOnTop(int turn)
    {
        ClockButton button = ClockButton.Of(turn, lastTurn: 45, takesOrders: false, handedIn: false);

        button.ShouldBe(new ClockButton("Game over", ClockPress.Nothing));
        button.IsDown.ShouldBeTrue();
    }
}
