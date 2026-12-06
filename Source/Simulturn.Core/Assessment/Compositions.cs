using Simulturn.Core.Model;

namespace Simulturn.Core.Assessment;

/// <summary>
/// One composition an army of an opponent may have, with its weight among the others.
/// </summary>
public readonly record struct ArmyVariant(Army Army, double Weight);

/// <summary>
/// The compositions an army of an opponent may have when only its number of units is known: the
/// sight shows the number, not the types. A client forecasts a fight against every variant and
/// weighs the results, instead of betting on one guess.
/// </summary>
public static class Compositions
{
    private static readonly ImmutableArray<Unit> _fighters = [.. Enum.GetValues<Unit>().Where(x => x != Unit.Dot)];

    /// <summary>
    /// Every fighting type alone, every pair of them and all of them, each in equal parts.
    /// </summary>
    private static readonly ImmutableArray<ImmutableArray<Unit>> _mixes =
    [
        .. _fighters.Select(x => ImmutableArray.Create(x)),
        .. _fighters.SelectMany((x, i) => _fighters.Skip(i + 1).Select(y => ImmutableArray.Create(x, y))),
        _fighters
    ];

    /// <summary>
    /// The fighting units spread over every mix, all mixes with the same weight. Without units
    /// there is one empty variant.
    /// </summary>
    public static ImmutableArray<ArmyVariant> Uniform(int units)
    {
        if (units <= 0)
        {
            return [new ArmyVariant(Army.Empty, 1)];
        }
        return [.. _mixes.Select(mix => new ArmyVariant(Spread(units, mix), 1.0 / _mixes.Length))];
    }

    /// <summary>
    /// The mixes weighted by what the opponent is known to train: the weight of a mix is how much
    /// of it its training slots cover, the overlap of the shares of the mix with the shares of the
    /// slots. A mix of types without a known slot weighs nothing. Without a known slot for a
    /// fighting unit every mix weighs the same, as in <see cref="Uniform"/>.
    /// </summary>
    /// <param name="units">The fighting units of the opponent.</param>
    /// <param name="trainingSlots">The units the known training buildings of the opponent train at once, see <c>Occupancy.TrainingSlots</c>; dots are ignored.</param>
    public static ImmutableArray<ArmyVariant> Weighted(int units, Army trainingSlots)
    {
        double slots = _fighters.Sum(x => (double)trainingSlots[x]);
        if (units <= 0 || slots <= 0)
        {
            return Uniform(units);
        }
        List<(ImmutableArray<Unit> Mix, double Overlap)> overlaps =
        [
            .. _mixes.Select(mix => (mix, _fighters.Sum(type => Math.Min(mix.Contains(type) ? 1.0 / mix.Length : 0, trainingSlots[type] / slots))))
        ];
        double total = overlaps.Sum(x => x.Overlap);
        return [.. overlaps.Select(x => new ArmyVariant(Spread(units, x.Mix), x.Overlap / total))];
    }

    /// <summary>
    /// The units spread over the types as evenly as whole units allow.
    /// </summary>
    private static Army Spread(int units, ImmutableArray<Unit> types)
    {
        return Army.PerUnit(unit =>
        {
            int index = types.IndexOf(unit);
            return index < 0 ? 0 : units / types.Length + (index < units % types.Length ? 1 : 0);
        });
    }
}
