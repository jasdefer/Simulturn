using System.Collections.Immutable;
using Simulturn.Core.Rules.Model;

namespace Simulturn.Web.Client.GameTable;

/// <summary>
/// What a player or the neutral guard is called on a slip. The colour alone never says whose something is.
/// </summary>
public static class OwnerName
{
    /// <summary>
    /// The name by the player id, or by <see cref="Neutral.Id"/>: the players are counted in seat order.
    /// </summary>
    public static string Of(GameSettings settings, string id)
    {
        if (id == Neutral.Id)
        {
            return "Guard";
        }

        ImmutableArray<string> seats = settings.SeatOrder();
        int seat = seats.IndexOf(id);
        return seat >= 0
            ? $"Player {seat + 1}"
            : throw new ArgumentException($"{id} is no player of the game.", nameof(id));
    }
}
