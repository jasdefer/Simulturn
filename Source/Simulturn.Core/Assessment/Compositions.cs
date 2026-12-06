using Simulturn.Core.Model;
using Simulturn.Core.Model.Report;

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
    /// The mixes weighted by what the opponent is expected to have: the weight of a mix is how much
    /// of it the expected army covers, the overlap of the shares of the mix with the shares of the
    /// expected army. A mix with a type the opponent is not expected to have weighs nothing. Without
    /// an expectation for a fighting unit every mix weighs the same, as in <see cref="Uniform"/>.
    /// </summary>
    /// <param name="units">The fighting units of the opponent.</param>
    /// <param name="expected">An army in the shares the opponent is expected to have, see <see cref="Expected"/>; only the shares count, dots are ignored.</param>
    public static ImmutableArray<ArmyVariant> Weighted(int units, Army expected)
    {
        double slots = _fighters.Sum(x => (double)expected[x]);
        if (units <= 0 || slots <= 0)
        {
            return Uniform(units);
        }
        List<(ImmutableArray<Unit> Mix, double Overlap)> overlaps =
        [
            .. _mixes.Select(mix => (mix, mix.Any(type => expected[type] <= 0)
                ? 0
                : _fighters.Sum(type => Math.Min(mix.Contains(type) ? 1.0 / mix.Length : 0, expected[type] / slots))))
        ];
        double total = overlaps.Sum(x => x.Overlap);
        return [.. overlaps.Select(x => new ArmyVariant(Spread(units, x.Mix), x.Overlap / total))];
    }

    /// <summary>
    /// The army the opponents are expected to have, in shares: what is known of it, and the units
    /// beyond that in the shares of the known training slots, without a known slot evenly. The
    /// more of the units is known, the more the known part counts; so a sighting long after a fight
    /// counts mostly what was trained since. Without any knowledge it is empty.
    /// </summary>
    /// <param name="known">The fighting units of the opponents known from fights, see <see cref="SurvivorsOf"/>.</param>
    /// <param name="units">The fighting units of the opponents the forecast is about.</param>
    /// <param name="trainingSlots">The units the known training buildings of the opponents train at once.</param>
    public static Army Expected(Army known, int units, Army trainingSlots)
    {
        known = known with { Dot = 0 };
        Army slots = trainingSlots with { Dot = 0 };
        if (known.IsEmpty && slots.IsEmpty)
        {
            return Army.Empty;
        }
        int rest = Math.Max(0, units - known.Total);
        Army production = slots.IsEmpty ? Army.PerUnit(x => x == Unit.Dot ? 0 : 1) : slots;
        // Both parts in whole units: the known army scaled by the size of the production, the
        // production by the units beyond the known ones.
        return production.Total * known + rest * production;
    }

    /// <summary>
    /// The fighting units the opponents kept in the fights of the turn, as far as the report shows
    /// them, or null when no opponent fought. A neutral army is no opponent.
    /// </summary>
    public static Army? SurvivorsOf(PlayerTurnReport report, string playerId)
    {
        Army survivors = Army.Empty;
        bool fought = false;
        foreach (FightReport fight in report.Fights.Values)
        {
            foreach ((string opponent, Army army) in fight.Armies.Where(x => x.Key != playerId && x.Key != Neutral.Id))
            {
                fought = true;
                survivors += (army - fight.Losses.GetValueOrDefault(opponent)) with { Dot = 0 };
            }
        }
        return fought ? survivors : null;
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
