using System.Collections.Immutable;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.GameTable;

/// <summary>
/// A fight as it is told on a slip: a sign per unit, the lost ones struck out, the side that is left first.
/// </summary>
public sealed record FightSummary(ImmutableArray<FightSide> Sides)
{
    private const int MostSingleSigns = 20;
    private const int UnitsOfAStack = 5;

    /// <summary>
    /// How many units a stack stands for, or null where every unit has its own sign. It holds for
    /// all sides of the fight, so that their rows can be compared.
    /// </summary>
    public int? StackSize => Sides.Any(side => side.Before.Total > MostSingleSigns) ? UnitsOfAStack : null;

    /// <summary>
    /// The side that is left, or null. At most one army is left after a fight, and it may be none.
    /// </summary>
    public FightSide? Winner => Sides.FirstOrDefault(side => !side.Left.IsEmpty);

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

    /// <summary>
    /// The signs of one unit type of a side: what is left, then what was lost, each with its stacks first.
    /// </summary>
    public ImmutableArray<FightSign> Signs(FightSide side, Unit unit)
    {
        return [.. Signs(side.Left[unit], lost: false), .. Signs(side.Lost[unit], lost: true)];
    }

    private IEnumerable<FightSign> Signs(int units, bool lost)
    {
        int stacks = StackSize is int size ? units / size : 0;
        int singles = units - stacks * (StackSize ?? 0);
        return Enumerable.Repeat(new FightSign(Stacked: true, lost), stacks)
            .Concat(Enumerable.Repeat(new FightSign(Stacked: false, lost), singles));
    }
}

/// <summary>
/// One army of a fight: how it came and what it lost.
/// </summary>
public sealed record FightSide(string Name, Pen Pen, Army Before, Army Lost)
{
    public Army Left => Before - Lost;
}

/// <summary>
/// One sign in the row of a unit type: a unit or a stack of them.
/// </summary>
public readonly record struct FightSign(bool Stacked, bool Lost);
