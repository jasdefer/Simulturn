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
/// <see cref="Neutral.Id"/>. A player is named by its seat, so its name is the same for everybody;
/// the pens belong to a perspective.
/// </summary>
public static class PlayerLabels
{
    private static readonly Pen[] _pens = [Pen.Own, Pen.Second, Pen.Third, Pen.Fourth];

    /// <summary>
    /// The labels for somebody who watches a game and sits on no seat: the pens go in seat order,
    /// so the first seat is drawn with <see cref="Pen.Own"/>.
    /// </summary>
    public static FrozenDictionary<string, PlayerLabel> Watching(GameSettings settings)
    {
        return Of(settings, settings.PlayerIds);
    }

    /// <summary>
    /// The labels for a player of the game: its own things are drawn with <see cref="Pen.Own"/>,
    /// the opponents get the other pens in seat order.
    /// </summary>
    public static FrozenDictionary<string, PlayerLabel> SeenBy(GameSettings settings, string playerId)
    {
        if (!settings.PlayerIds.Contains(playerId))
        {
            throw new ArgumentException($"Unknown player id '{playerId}'.", nameof(playerId));
        }
        return Of(settings, [playerId, .. settings.PlayerIds.Where(seat => seat != playerId)]);
    }

    private static FrozenDictionary<string, PlayerLabel> Of(GameSettings settings, ImmutableArray<string> inOrderOfThePens)
    {
        if (inOrderOfThePens.Length > _pens.Length)
        {
            throw new ArgumentException($"There are pens for {_pens.Length} players, the settings have {inOrderOfThePens.Length}.", nameof(settings));
        }

        Dictionary<string, PlayerLabel> labels = new() { [Neutral.Id] = new PlayerLabel("Guard", Pen.Neutral) };
        for (int pen = 0; pen < inOrderOfThePens.Length; pen++)
        {
            string playerId = inOrderOfThePens[pen];
            labels[playerId] = new PlayerLabel($"Player {settings.PlayerIds.IndexOf(playerId) + 1}", _pens[pen]);
        }
        return labels.ToFrozenDictionary();
    }
}
