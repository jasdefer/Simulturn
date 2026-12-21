using System.Collections.Frozen;
using System.Collections.Immutable;
using Simulturn.Core.Rules.Model;

namespace Simulturn.Web.Client.Signs;

/// <summary>
/// Which pen draws the things of which player. The neutral armies have their pen under
/// <see cref="Neutral.Id"/>.
/// </summary>
public static class Pens
{
    private static readonly Pen[] _seatPens = [Pen.Own, Pen.Second, Pen.Third, Pen.Fourth];

    /// <summary>
    /// The pens of somebody who watches a game and sits on no seat: the players get the pens in
    /// seat order, so the first seat is drawn with <see cref="Pen.Own"/>.
    /// </summary>
    public static FrozenDictionary<string, Pen> Watching(GameSettings settings)
    {
        ImmutableArray<string> seats = settings.SeatOrder();
        if (seats.Length > _seatPens.Length)
        {
            throw new ArgumentException($"There are pens for {_seatPens.Length} players, the settings have {seats.Length}.", nameof(settings));
        }

        Dictionary<string, Pen> pens = new() { [Neutral.Id] = Pen.Neutral };
        for (int seat = 0; seat < seats.Length; seat++)
        {
            pens[seats[seat]] = _seatPens[seat];
        }
        return pens.ToFrozenDictionary();
    }
}
