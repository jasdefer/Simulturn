using System.Collections.Immutable;
using Simulturn.Core.Assessment;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Web.Client.Sheets;

/// <summary>
/// One turn of a game as the player at the table has it, and all the table gets of a game: what
/// the player sees, what it ordered, and what it knows from this and every earlier view. It holds
/// nothing the player is not allowed to know. Whoever holds the game (the browser itself or a
/// server) hands out the view and the commands of the player; the client puts its sheets together
/// with <see cref="After"/> and so carries the knowledge itself. The sheets of a game lie in turn
/// order, the start first.
/// </summary>
/// <param name="Commands">
/// The orders the player gave on this sheet, or on the sheet of the open turn has entered so far. They
/// are kept nowhere else: whoever holds the sheets replaces the open one when an order is entered.
/// </param>
public sealed record PlayerSheet(PlayerGameState View, ImmutableDictionary<Hexagon, Command> Commands, Knowledge Knowledge)
{
    /// <summary>
    /// The sheet of the next turn, or the first one without a previous sheet.
    /// </summary>
    public static PlayerSheet After(PlayerSheet? previous, PlayerGameState view, ImmutableDictionary<Hexagon, Command> commands)
    {
        return new PlayerSheet(view, commands, Knowledge.After(previous?.Knowledge, view));
    }
}
