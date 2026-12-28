using System.Collections.Immutable;
using Simulturn.Core.Assessment;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Web.Client.Sheets;

/// <summary>
/// One turn of a game as the player at the table has it, and all the table gets of a game: what
/// the player sees, what it ordered, and what it knows from this and every earlier view. It holds
/// nothing the player is not allowed to know, so whoever holds the game (the browser itself or a
/// server) can hand it out. The sheets of a game lie in turn order, the start first.
/// </summary>
/// <param name="Commands">The orders the player gave on this sheet; empty while there are none.</param>
public sealed record PlayerSheet(PlayerGameState View, ImmutableDictionary<Hexagon, Command> Commands, Knowledge Knowledge)
{
    /// <summary>
    /// The sheet of the next turn, or the first one without a previous sheet.
    /// </summary>
    public static PlayerSheet After(PlayerSheet? previous, PlayerGameState view, ImmutableDictionary<Hexagon, Command> commands)
    {
        return new PlayerSheet(view, commands, Knowledge.After(previous?.Knowledge, view));
    }

    /// <summary>
    /// How many turns ago something was seen, zero for what is seen on this sheet. What was never
    /// seen is known from the start of the map.
    /// </summary>
    /// <param name="seenIn">The turn of the sighting, as <see cref="Known{T}"/> gives it.</param>
    public int Age(ushort? seenIn) => View.Turn - (seenIn ?? 0);
}
