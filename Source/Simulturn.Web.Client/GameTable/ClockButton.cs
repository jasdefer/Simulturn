namespace Simulturn.Web.Client.GameTable;

/// <summary>What a press on the button of the clock does.</summary>
public enum ClockPress
{
    HandIn,

    /// <summary>An old sheet lies on top: whoever looks at it wants back to the open turn and hands in nothing.</summary>
    GoToOpenTurn,

    Nothing
}

/// <summary>
/// The button of the clock, as it stands now: the word on it and what a press does. The clock belongs
/// to the game and not to the sheet on top, so its word is about the open turn whatever is looked at.
/// </summary>
public sealed record ClockButton(string Word, ClockPress Press)
{
    /// <summary>
    /// How long the button stays down at least. A bot answers at once: a shorter press would hardly be
    /// seen, and a second one right after it would hand in the next turn without orders.
    /// </summary>
    public static readonly TimeSpan TimeDown = TimeSpan.FromSeconds(0.5);

    /// <summary>A button that does nothing is down.</summary>
    public bool IsDown => Press is ClockPress.Nothing;

    /// <param name="turn">The turn of the sheet on top.</param>
    /// <param name="lastTurn">The turn of the last sheet, the open one while the game runs.</param>
    /// <param name="takesOrders">Whether the player can still order in the last turn.</param>
    /// <param name="handedIn">Whether the player has just handed in and the button is still down.</param>
    public static ClockButton Of(int turn, int lastTurn, bool takesOrders, bool handedIn)
    {
        if (handedIn)
        {
            return new ClockButton("Done", ClockPress.Nothing);
        }
        if (!takesOrders)
        {
            return new ClockButton("Game over", ClockPress.Nothing);
        }
        return turn == lastTurn
            ? new ClockButton("End turn", ClockPress.HandIn)
            : new ClockButton($"Go to turn {lastTurn}", ClockPress.GoToOpenTurn);
    }
}
