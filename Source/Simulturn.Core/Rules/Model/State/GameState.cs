namespace Simulturn.Core.Rules.Model.State;

/// <summary>
/// Everything of a game that changes from turn to turn, without fog of war. The map and the
/// players are not repeated here: the hexagons are the keys of <see cref="GameSettings.HexagonSettings"/>,
/// the players the keys of <see cref="PlayerStates"/>. A game starts with
/// <see cref="Engine.StartState.Of"/> and goes on with <see cref="Engine.TurnResolution.Resolve"/>.
/// Whoever builds a state by hand, a test or a client that tries out what it believes, is
/// responsible for its parts fitting together; <see cref="Engine.StateValidator"/> checks them.
/// </summary>
public sealed record GameState
{
    public required GameSettings GameSettings { get; init; }

    public required ushort Turn { get; init; }

    /// <summary>
    /// The state of every player, keyed by player id.
    /// </summary>
    public required ImmutableDictionary<string, PlayerState> PlayerStates { get; init; }

    /// <summary>
    /// The matter every hexagon of the map has left.
    /// </summary>
    public required ImmutableDictionary<Hexagon, int> RemainingMatter { get; init; }

    /// <summary>
    /// The neutral armies that are still standing, keyed by hexagon. Holds no empty entries.
    /// See <see cref="Neutral"/>.
    /// </summary>
    public required ImmutableDictionary<Hexagon, Army> NeutralArmies { get; init; }
}
