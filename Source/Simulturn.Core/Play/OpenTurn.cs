using Simulturn.Core.Model;
using Simulturn.Core.Model.Commands;
using Simulturn.Core.Model.Report;
using Simulturn.Core.Model.State;

namespace Simulturn.Core.Play;

/// <summary>
/// A turn the players are still submitting their commands for: the result it starts from and
/// what was submitted so far. It is a value: <see cref="Game.Submit"/> gives the one to
/// go on with and changes nothing. It knows everything, so it stays with whoever runs the game;
/// a player gets the view of <see cref="Engine.FogOfWar"/> on <see cref="Last"/>.
/// </summary>
public sealed record OpenTurn
{
    /// <summary>
    /// The last resolved turn, or the start of the game.
    /// </summary>
    public required TurnResult Last { get; init; }

    /// <summary>
    /// The accepted commands of the open turn, keyed by player id.
    /// </summary>
    public required ImmutableDictionary<string, ImmutableDictionary<Hexagon, Command>> Submissions { get; init; }

    public GameState State => Last.State;
}
