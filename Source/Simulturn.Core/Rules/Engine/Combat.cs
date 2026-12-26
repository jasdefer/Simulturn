using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Core.Rules.Model.Upgrades;

namespace Simulturn.Core.Rules.Engine;

/// <summary>
/// The fight rule. Knows only armies and upgrade levels, not where the armies stand.
/// The turn resolution and a forecast of a client call the same method, they differ only in what they pass.
/// </summary>
public static class Combat
{
    /// <summary>
    /// Resolves the fight of all armies on one hexagon, keyed by player id.
    /// Every army fights every other army with its full strength (<see cref="Duel"/>). The losses
    /// of an army add up over its fights and end at the army itself: only the strongest army can
    /// survive, and only if the other armies together do not wear it down.
    /// </summary>
    public static FightReport Fight(GameSettings settings, IReadOnlyDictionary<string, Combatant> combatants)
    {
        ImmutableArray<KeyValuePair<string, Combatant>> sides = [.. combatants];
        Army[] losses = new Army[sides.Length];
        for (int i = 0; i < sides.Length - 1; i++)
        {
            for (int j = i + 1; j < sides.Length; j++)
            {
                DuelReport duel = Duel(settings, sides[i].Value, sides[j].Value);
                losses[i] += duel.First.Losses;
                losses[j] += duel.Second.Losses;
            }
        }

        var armies = ImmutableDictionary.CreateBuilder<string, Army>();
        var reportedLosses = ImmutableDictionary.CreateBuilder<string, Army>();
        var upgradeLevels = ImmutableDictionary.CreateBuilder<string, ImmutableDictionary<Upgrade, byte>>();
        for (int i = 0; i < sides.Length; i++)
        {
            (string playerId, Combatant combatant) = sides[i];
            armies.Add(playerId, combatant.Army);
            reportedLosses.Add(playerId, Army.Min(combatant.Army, losses[i]));
            upgradeLevels.Add(playerId, UpgradeRules.ActingOn(settings, combatant.UpgradeLevels, combatant.Army));
        }
        return new FightReport()
        {
            Armies = armies.ToImmutable(),
            Losses = reportedLosses.ToImmutable(),
            UpgradeLevels = upgradeLevels.ToImmutable()
        };
    }

    /// <summary>
    /// Two armies against each other, with everything the rule computes on the way. First the
    /// counters kill: every unit kills one unit of the type it counters (<see cref="CounteredBy"/>),
    /// both sides at once and counted from the armies as they came. Then the units left measure
    /// their strength: a type counts its number to the power of its exponent, a dot the dot
    /// strength. The weaker side loses everything, the stronger one the fraction of its remaining
    /// units that matches the strength ratio, rounded to the nearest unit; a narrow winner can be
    /// left without a unit. Two sides of the same strength destroy each other.
    /// <see cref="Fight"/> is what gives the result of a fight; this explains it.
    /// </summary>
    public static DuelReport Duel(GameSettings settings, Combatant first, Combatant second)
    {
        Army counterLosses1 = GetCounterLosses(first.Army, second.Army);
        Army counterLosses2 = GetCounterLosses(second.Army, first.Army);
        double strength1 = GetStrength(settings, first, counterLosses1);
        double strength2 = GetStrength(settings, second, counterLosses2);
        return new DuelReport(
            new DuelSide(first.Army, counterLosses1, strength1, GetLosses(first.Army, counterLosses1, strength1, strength2)),
            new DuelSide(second.Army, counterLosses2, strength2, GetLosses(second.Army, counterLosses2, strength2, strength1)));
    }

    /// <summary>
    /// The unit type that counters the given one, or null when nothing counters it. Dots counter
    /// nothing and are countered by nothing.
    /// </summary>
    public static Unit? CounteredBy(Unit unit) => unit switch
    {
        Unit.Triangle => Unit.Square,
        Unit.Square => Unit.Circle,
        Unit.Circle => Unit.Triangle,
        Unit.Dot => null,
        _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, null)
    };

    /// <summary>
    /// The unit types that counter each other, every type <see cref="CounteredBy"/> names a
    /// counter for. They are the types an army is trained of to fight; the dot is not one of them.
    /// </summary>
    public static ImmutableArray<Unit> CounteringUnits { get; } = [.. EnumValues.Units.Where(x => CounteredBy(x) is not null)];

    /// <summary>
    /// The fight exponent of an army whose player has the given upgrade levels: the exponent of
    /// the settings plus the bonus of every upgrade on the unit types it acts on. Only the level
    /// a player has counts, the levels before it add nothing. Dots have no exponent, they count
    /// one by one with <see cref="GameSettings.DotFightStrength"/>.
    /// </summary>
    public static Army GetExponent(GameSettings settings, IReadOnlyDictionary<Upgrade, byte> upgradeLevels)
    {
        Army exponent = settings.FightExponent;
        foreach ((_, UpgradeEffect effect) in UpgradeRules.Effects(settings, upgradeLevels))
        {
            if (effect.Value is FightExponentBonus bonus)
            {
                exponent += bonus.Bonus;
            }
        }
        return exponent;
    }

    /// <summary>
    /// What the counters of the opponent kill of the army: every countering unit kills one of its
    /// targets, as far as there are targets.
    /// </summary>
    private static Army GetCounterLosses(Army army, Army opponent)
    {
        return Army.PerUnit(unit => CounteredBy(unit) is Unit counter
            ? Math.Min(army[unit], opponent[counter])
            : 0);
    }

    /// <summary>
    /// The strength of what the counters left of the army of a combatant.
    /// </summary>
    private static double GetStrength(GameSettings settings, Combatant combatant, Army counterLosses)
    {
        Army exponent = GetExponent(settings, combatant.UpgradeLevels);
        double strength = 0;
        foreach (Unit unit in EnumValues.Units)
        {
            int left = combatant.Army[unit] - counterLosses[unit];
            if (unit == Unit.Dot)
            {
                strength += left * (settings.DotFightStrength / 100d);
            }
            else if (left > 0)
            {
                strength += Math.Pow(left, exponent[unit] / 100d);
            }
        }
        return strength;
    }

    private static Army GetLosses(Army army, Army counterLosses, double strength, double opponentStrength)
    {
        if (strength <= opponentStrength)
        {
            return army;
        }
        return counterLosses + Round(army - counterLosses, opponentStrength / strength);
    }

    /// <summary>
    /// The given fraction of an army in whole units. The number of units is the fraction of the
    /// whole army rounded to the nearest unit; the types with the largest remainders give the
    /// units that the rounding adds, in the order of <see cref="Unit"/> when two are the same.
    /// </summary>
    private static Army Round(Army army, double fraction)
    {
        int total = (int)Math.Round(army.Total * fraction, MidpointRounding.AwayFromZero);
        Army rounded = army.ScaleAndFloor(fraction);
        for (int missing = total - rounded.Total; missing > 0; missing--)
        {
            Unit next = default;
            double largest = double.MinValue;
            foreach (Unit unit in EnumValues.Units)
            {
                // Below zero for a type that already got its unit, so no type gets a second one.
                double remainder = army[unit] * fraction - rounded[unit];
                if (remainder > largest)
                {
                    (next, largest) = (unit, remainder);
                }
            }
            rounded = rounded.AddUnit(next, 1);
        }
        return rounded;
    }
}
