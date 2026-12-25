using Simulturn.Core.Assessment;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;

namespace Simulturn.Bots.Catalog.Rules;

/// <summary>
/// The compositions the <see cref="RuleBot"/> assumes an army of an opponent may have when only
/// its number of units is known: the sight shows the number, not the types. These are guesses of
/// the bot, not rules: every type alone, every pair and all of them, each in equal parts, weighted
/// by what the bot expects of the opponent (<see cref="Expected"/>).
/// </summary>
internal static class Compositions
{
    private static readonly ImmutableArray<ImmutableArray<Unit>> _mixes =
    [
        .. Combat.CounteringUnits.Select(x => ImmutableArray.Create(x)),
        .. Combat.CounteringUnits.SelectMany((x, i) => Combat.CounteringUnits.Skip(i + 1).Select(y => ImmutableArray.Create(x, y))),
        Combat.CounteringUnits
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
    /// of it the expected mix covers, the overlap of the shares of the two. A mix with a type the
    /// opponent is not expected to have weighs nothing. Without an expectation every mix weighs the
    /// same, as in <see cref="Uniform"/>.
    /// </summary>
    public static ImmutableArray<ArmyVariant> Weighted(int units, ExpectedMix expected)
    {
        if (units <= 0 || expected.IsNone)
        {
            return Uniform(units);
        }
        List<(ImmutableArray<Unit> Mix, double Overlap)> overlaps =
        [
            .. _mixes.Select(mix => (mix, mix.Any(type => expected[type] <= 0)
                ? 0
                : Combat.CounteringUnits.Sum(type => Math.Min(mix.Contains(type) ? 1.0 / mix.Length : 0, expected[type]))))
        ];
        double total = overlaps.Sum(x => x.Overlap);
        return [.. overlaps.Select(x => new ArmyVariant(Spread(units, x.Mix), x.Overlap / total))];
    }

    /// <summary>
    /// The mix an opponent is expected to have: what it kept in its last fight, and the units beyond
    /// that in the shares of its known training slots, without a known slot evenly. The more of the
    /// units is known, the more the known part counts; so a sighting long after a fight counts
    /// mostly what was trained since. Without any knowledge nothing is expected.
    /// </summary>
    /// <param name="lastSurvivors">The fighting units the opponent kept in its last fight with the player.</param>
    /// <param name="units">The fighting units of the opponent the forecast is about.</param>
    /// <param name="trainingSlots">The units the known training buildings of the opponent train at once.</param>
    public static ExpectedMix Expected(Army lastSurvivors, int units, Army trainingSlots)
    {
        Army known = lastSurvivors with { Dot = 0 };
        Army slots = trainingSlots with { Dot = 0 };
        if (known.IsEmpty && slots.IsEmpty)
        {
            return ExpectedMix.None;
        }
        int rest = Math.Max(0, units - known.Total);
        Army production = slots.IsEmpty ? new Army() { Triangle = 1, Circle = 1, Square = 1 } : slots;
        // Both parts in whole units: the known army scaled by the size of the production, the
        // production by the units beyond the known ones.
        return ExpectedMix.Of(production.Total * known + rest * production);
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
