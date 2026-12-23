using System.Collections.Frozen;
using System.Collections.Immutable;
using Simulturn.Core.Rules.Model;

namespace Simulturn.Web.Client.Signs;

/// <summary>
/// How a player or the neutral guard appears wherever something of theirs is shown: the name and
/// the pen. The colour alone never says whose something is.
/// </summary>
public sealed record PlayerLabel(string Name, Pen Pen);

/// <summary>
/// The labels of everybody in a game by player id. The neutral armies have theirs under
/// <see cref="Neutral.Id"/>.
/// </summary>
public static class PlayerLabels
{
    private static readonly Pen[] _seatPens = [Pen.Own, Pen.Second, Pen.Third, Pen.Fourth];

    /// <summary>
    /// The labels for somebody who watches a game and sits on no seat: the players are counted and
    /// get the pens in seat order, so the first seat is drawn with <see cref="Pen.Own"/>.
    /// </summary>
    public static FrozenDictionary<string, PlayerLabel> Watching(GameSettings settings)
    {
        ImmutableArray<string> seats = settings.SeatOrder();
        if (seats.Length > _seatPens.Length)
        {
            throw new ArgumentException($"There are pens for {_seatPens.Length} players, the settings have {seats.Length}.", nameof(settings));
        }

        Dictionary<string, PlayerLabel> labels = new() { [Neutral.Id] = new PlayerLabel("Guard", Pen.Neutral) };
        for (int seat = 0; seat < seats.Length; seat++)
        {
            labels[seats[seat]] = new PlayerLabel($"Player {seat + 1}", _seatPens[seat]);
        }
        return labels.ToFrozenDictionary();
    }
}
