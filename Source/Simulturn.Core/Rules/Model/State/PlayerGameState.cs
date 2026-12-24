using Simulturn.Core.Rules.Model.Report;

namespace Simulturn.Core.Rules.Model.State;

/// <summary>
/// Everything a single player is allowed to know about the game.
/// A client, a bot included, must only receive this view, never the full <see cref="GameState"/>.
/// </summary>
public sealed record PlayerGameState
{
    public required string PlayerId { get; init; }
    public required ushort Turn { get; init; }
    public required GameSettings GameSettings { get; init; }

    /// <summary>
    /// The ids of all players in the game, including the own player id, in no particular order.
    /// </summary>
    public required ImmutableArray<string> PlayerIds { get; init; }

    /// <summary>
    /// The full own state of the player.
    /// </summary>
    public required PlayerState PlayerState { get; init; }

    /// <summary>
    /// What the player sees on every hexagon of the map in this turn.
    /// </summary>
    public required ImmutableDictionary<Hexagon, HexagonObservation> Observations { get; init; }

    /// <summary>
    /// What the player is allowed to know about the resolution of the previous turn, the one
    /// that led to this state. Empty at the start of the game.
    /// </summary>
    public required PlayerTurnReport Report { get; init; }

    /// <summary>
    /// The defeated players and the outcome of the game, known to every player.
    /// </summary>
    public required GameStanding Standing { get; init; }
}
