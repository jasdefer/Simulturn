using Simulturn.Core.Rules.Model;

namespace Simulturn.Bots.Catalog.Search;

/// <summary>
/// The entries of a dictionary in an order of their hexagons: a dictionary has another order in every
/// run of the program, and a bot that goes by it plays a game only once.
/// </summary>
internal static class SortedEntries
{
    public static IReadOnlyList<KeyValuePair<Hexagon, TValue>> ByHexagon<TValue>(ImmutableDictionary<Hexagon, TValue> entries, Comparison<Hexagon> order)
    {
        return InOrder(entries, order);
    }

    /// <summary>
    /// What completes first comes first, then in the order of the hexagons.
    /// </summary>
    public static IReadOnlyList<KeyValuePair<TurnHexagon, TValue>> ByTurn<TValue>(ImmutableDictionary<TurnHexagon, TValue> entries, Comparison<Hexagon> order)
    {
        return InOrder(entries, (x, y) => x.Turn != y.Turn ? x.Turn.CompareTo(y.Turn) : order(x.Hexagon, y.Hexagon));
    }

    private static List<KeyValuePair<TKey, TValue>> InOrder<TKey, TValue>(ImmutableDictionary<TKey, TValue> entries, Comparison<TKey> compare)
        where TKey : notnull
    {
        // The dictionaries of a state hold a handful of entries. Putting each in its place while
        // copying is several times faster than a sort, and a bot that plays ahead asks all the time.
        List<KeyValuePair<TKey, TValue>> sorted = new(entries.Count);
        if (entries.IsEmpty)
        {
            return sorted;
        }
        foreach (KeyValuePair<TKey, TValue> entry in entries)
        {
            int at = sorted.Count;
            sorted.Add(entry);
            while (at > 0 && compare(sorted[at - 1].Key, entry.Key) > 0)
            {
                sorted[at] = sorted[at - 1];
                at--;
            }
            sorted[at] = entry;
        }
        return sorted;
    }
}
