using System.Collections.Immutable;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.GameTable;

/// <summary>
/// A fight as it is told on a slip: who fought whom and how it ended, the side that is left first.
/// </summary>
public sealed record FightSummary(ImmutableArray<FightSide> Sides)
{
    /// <summary>
    /// The result in one sentence. At most one army is left after a fight, and it may be none.
    /// </summary>
    public string Result
    {
        get
        {
            FightSide? winner = Sides.FirstOrDefault(side => !side.Left.IsEmpty);
            return winner is null
                ? $"{Names(Sides)} wiped each other out"
                : $"{winner.Name} beat {Names(Sides.Where(side => side != winner))}";
        }
    }

    public static FightSummary Of(FightReport fight, GameSettings settings, IReadOnlyDictionary<string, Pen> pens)
    {
        return new FightSummary(
        [
            .. fight.Armies
                .Select(army => new FightSide(OwnerName.Of(settings, army.Key), pens[army.Key], army.Value, fight.Losses[army.Key]))
                .OrderBy(side => side.Left.IsEmpty)
                .ThenBy(side => side.Pen)
        ]);
    }

    private static string Names(IEnumerable<FightSide> sides)
    {
        string[] names = [.. sides.Select(side => side.Name)];
        return names.Length == 1 ? names[0] : $"{string.Join(", ", names[..^1])} and {names[^1]}";
    }
}

/// <summary>
/// One army of a fight: how it came and what it lost.
/// </summary>
public sealed record FightSide(string Name, Pen Pen, Army Before, Army Lost)
{
    public Army Left => Before - Lost;
}
