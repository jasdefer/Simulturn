namespace Simulturn.Web.Client.GameTable;

/// <summary>
/// Leafing through the turns of a game on the pad: which turn lies on top after a step, and what
/// the corners of the top sheet say.
/// </summary>
public static class Leafing
{
    /// <summary>
    /// The turn a number of sheets further (back if negative), never before the start or after the last turn.
    /// </summary>
    public static int Step(int turn, int sheets, int lastTurn) => Math.Clamp(turn + sheets, 0, lastTurn);

    /// <summary>
    /// The turn a key leafs to: the arrows one sheet, Home and End to the first and the last turn.
    /// Any other key leaves the turn where it is.
    /// </summary>
    public static int AfterKey(int turn, string key, int lastTurn)
    {
        return key switch
        {
            "ArrowLeft" => Step(turn, -1, lastTurn),
            "ArrowRight" => Step(turn, 1, lastTurn),
            "Home" => 0,
            "End" => lastTurn,
            _ => turn
        };
    }

    /// <summary>
    /// The name of the sheet beneath, or nothing on the first turn.
    /// </summary>
    public static string? BackLabel(int turn) => turn > 0 ? Name(turn - 1) : null;

    /// <summary>
    /// The name of the sheet above, or nothing on the last turn.
    /// </summary>
    public static string? ForwardLabel(int turn, int lastTurn) => turn < lastTurn ? Name(turn + 1) : null;

    private static string Name(int turn) => $"Turn {turn}";
}
