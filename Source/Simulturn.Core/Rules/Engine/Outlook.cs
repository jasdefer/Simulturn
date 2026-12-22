using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Core.Rules.Engine;

/// <summary>
/// What the player of a view holds in a later turn if nobody interferes. It writes out no rule:
/// it lets the turns pass with the phases of the turn resolution that concern one player alone
/// (<see cref="PlayerTurn"/>) and gives a <see cref="PlayerState"/>, so a client asks a later
/// turn with the same function it asks the current one with (<see cref="Costs.Budget"/> for the
/// matter and the space, <see cref="Occupancy"/> for what is free).
/// </summary>
public static class Outlook
{
    private static readonly IReadOnlyDictionary<Hexagon, Command> _noCommands = ImmutableDictionary<Hexagon, Command>.Empty;

    /// <summary>
    /// The state of the player at the start of the given turn: the commands are the orders of the
    /// current turn, no order follows them. Trainings, constructions and researches complete, the
    /// income comes in, the armies move as ordered. Nothing an opponent does is foreseen: no
    /// fight, no destruction, no canceled order, no defeat. The income counts only the matter the
    /// player sees on a hexagon, and nobody else harvests it.
    /// </summary>
    /// <param name="commands">The orders of the current turn. They must be valid.</param>
    /// <param name="turn">A turn after the current one.</param>
    public static PlayerState At(PlayerGameState view, IReadOnlyDictionary<Hexagon, Command> commands, ushort turn)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(turn, view.Turn);
        GameSettings settings = view.GameSettings;
        PlayerStateBuilder player = PlayerStateBuilder.FromPlayerState(view.PlayerState);
        Dictionary<Hexagon, int> remainingMatter = KnownMatter(view);
        HashSet<Hexagon> entered = [];
        for (ushort resolved = view.Turn; resolved < turn; resolved++)
        {
            PlayerTurn.Resolve(settings, resolved, player, resolved == view.Turn ? commands : _noCommands, remainingMatter, entered);
            player.StartNextTurn();
        }
        return player.ToPlayerState(settings);
    }

    /// <summary>
    /// The matter left on every hexagon as far as the player sees it; a hexagon out of sight counts as empty.
    /// </summary>
    internal static Dictionary<Hexagon, int> KnownMatter(PlayerGameState view)
    {
        return view.GameSettings.HexagonSettings.Keys.ToDictionary(
            hexagon => hexagon,
            hexagon => view.Observations.TryGetValue(hexagon, out HexagonObservation? observation) ? observation.RemainingMatter ?? 0 : 0);
    }
}
