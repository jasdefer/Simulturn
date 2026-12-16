using Simulturn.Core.Model;
using Simulturn.Core.Model.Commands;
using Simulturn.Core.Model.Report;

namespace Simulturn.Core.Play;

/// <summary>
/// A game from its start until now: the commands of every turn and where the game stands.
/// It never changes, a submission gives a new one (<see cref="Session.Submit"/>). Whoever
/// runs the game holds it: in memory, or stored as the settings, <see cref="Turns"/> and
/// <see cref="Pending"/>.
/// </summary>
public sealed record GameSession
{
    /// <summary>
    /// The commands of every resolved turn, in turn order: the first entry is the first turn.
    /// </summary>
    public required ImmutableArray<TurnCommands> Turns { get; init; }

    /// <summary>
    /// What was submitted for the open turn so far. Once every awaited player has submitted,
    /// the turn is resolved and this becomes the next entry of <see cref="Turns"/>.
    /// </summary>
    public required TurnCommands Pending { get; init; }

    /// <summary>
    /// The state and the report of the last resolved turn, at the start of the game the start
    /// state with an empty report. It follows from the settings and <see cref="Turns"/> and is
    /// only kept so that nobody computes it again. It is all-knowing: a player gets
    /// <see cref="Session.View"/>.
    /// </summary>
    public required TurnResult Current { get; init; }

    public GameSettings Settings => Current.State.GameSettings;
}

/// <summary>
/// The commands of one turn, keyed by player id. A player who is defeated has no entry.
/// </summary>
public sealed record TurnCommands(ImmutableDictionary<string, ImmutableDictionary<Hexagon, Command>> ByPlayer)
{
    public static TurnCommands Empty { get; } = new(ImmutableDictionary<string, ImmutableDictionary<Hexagon, Command>>.Empty);
}
