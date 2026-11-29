using Simulturn.Core.Model;
using Simulturn.Core.Model.Report;
using Simulturn.Core.Model.Upgrades;

namespace Simulturn.Core.Engine;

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
    /// survive, and only if the other armies together do not wear it down. The losses are rounded
    /// once per army, to the nearest unit; a narrow winner can be left without a unit.
    /// </summary>
    public static FightReport Fight(GameSettings settings, IReadOnlyDictionary<string, Combatant> combatants)
    {
        List<(string PlayerId, Combatant Combatant)> sides = [.. combatants.Select(x => (x.Key, x.Value))];

        Dictionary<string, FractionalArmy> losses = sides.ToDictionary(x => x.PlayerId, _ => FractionalArmy.Empty);
        for (int i = 0; i < sides.Count - 1; i++)
        {
            for (int j = i + 1; j < sides.Count; j++)
            {
                DuelReport duel = Duel(settings, sides[i].Combatant, sides[j].Combatant);
                losses[sides[i].PlayerId] += duel.First.Losses;
                losses[sides[j].PlayerId] += duel.Second.Losses;
            }
        }

        return new FightReport()
        {
            Armies = sides.ToImmutableDictionary(x => x.PlayerId, x => x.Combatant.Army),
            Losses = sides.ToImmutableDictionary(x => x.PlayerId, x => Round(x.Combatant.Army, losses[x.PlayerId])),
            UpgradeLevels = combatants.ToImmutableDictionary(x => x.Key, x => UpgradeRules.ActingOn(settings, x.Value.UpgradeLevels, x.Value.Army))
        };
    }

    /// <summary>
    /// Two armies against each other, with everything the rule computes on the way and nothing
    /// rounded. First the counters kill: every unit kills <see cref="GameSettings.CounterStrength"/>
    /// units of the type it counters (<see cref="CounteredBy"/>), both sides at once and counted
    /// from the armies as they came. Then the units left measure their strength: a type counts
    /// its number to the power of its exponent, a dot the dot strength. The weaker side loses
    /// everything, the stronger one the fraction of its remaining units that matches the strength
    /// ratio. Two sides of the same strength destroy each other.
    /// <see cref="Fight"/> is what gives the result of a fight; this explains it.
    /// </summary>
    public static DuelReport Duel(GameSettings settings, Combatant first, Combatant second)
    {
        FractionalArmy counterLosses1 = GetCounterLosses(settings, first.Army, second.Army);
        FractionalArmy counterLosses2 = GetCounterLosses(settings, second.Army, first.Army);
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
    /// The fight exponent of an army whose player has the given upgrade levels: the exponent of
    /// the settings plus the bonus of every upgrade on the unit types it acts on. Only the level
    /// a player has counts, the levels before it add nothing. Dots have no exponent, they count
    /// one by one with <see cref="GameSettings.DotFightStrength"/>.
    /// </summary>
    public static Army GetExponent(GameSettings settings, IReadOnlyDictionary<Upgrade, byte> upgradeLevels)
    {
        Army exponent = settings.FightExponent;
        foreach ((UpgradeDefinition definition, UpgradeEffect effect) in UpgradeRules.Effects(settings, upgradeLevels))
        {
            if (effect.Value is not FightExponentBonus bonus)
            {
                continue;
            }
            foreach (Unit unit in definition.AffectedUnits)
            {
                exponent = exponent.AddUnit(unit, bonus.Bonus);
            }
        }
        return exponent;
    }

    /// <summary>
    /// What the counters of the opponent kill of the army: every countering unit kills the
    /// counter strength of its targets, as far as there are targets.
    /// </summary>
    private static FractionalArmy GetCounterLosses(GameSettings settings, Army army, Army opponent)
    {
        double counterStrength = settings.CounterStrength / 100d;
        return FractionalArmy.PerUnit(unit => CounteredBy(unit) is Unit counter
            ? Math.Min(army[unit], counterStrength * opponent[counter])
            : 0);
    }

    /// <summary>
    /// The strength of what the counters left of the army of a combatant.
    /// </summary>
    private static double GetStrength(GameSettings settings, Combatant combatant, FractionalArmy counterLosses)
    {
        Army exponent = GetExponent(settings, combatant.UpgradeLevels);
        double strength = 0;
        foreach (Unit unit in EnumValues.Units)
        {
            double left = combatant.Army[unit] - counterLosses[unit];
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

    private static FractionalArmy GetLosses(Army army, FractionalArmy counterLosses, double strength, double opponentStrength)
    {
        if (strength <= opponentStrength)
        {
            return FractionalArmy.Of(army);
        }
        double fraction = opponentStrength / strength;
        return FractionalArmy.PerUnit(unit => counterLosses[unit] + (army[unit] - counterLosses[unit]) * fraction);
    }

    /// <summary>
    /// The losses of an army in whole units. The number of lost units is the sum of the losses
    /// rounded to the nearest unit; the types with the largest fractions give the units that the
    /// rounding adds, in the order of <see cref="Unit"/> when two are the same.
    /// </summary>
    private static Army Round(Army army, FractionalArmy losses)
    {
        FractionalArmy capped = FractionalArmy.PerUnit(unit => Math.Min(army[unit], losses[unit]));
        int total = (int)Math.Round(capped.Total, MidpointRounding.AwayFromZero);
        int roundedDown = EnumValues.Units.Sum(unit => (int)Math.Floor(capped[unit]));
        HashSet<Unit> roundedUp =
        [
            .. EnumValues.Units
                .OrderByDescending(unit => capped[unit] - Math.Floor(capped[unit]))
                .ThenBy(unit => unit)
                .Take(total - roundedDown)
        ];
        return Army.PerUnit(unit => (int)Math.Floor(capped[unit]) + (roundedUp.Contains(unit) ? 1 : 0));
    }
}
