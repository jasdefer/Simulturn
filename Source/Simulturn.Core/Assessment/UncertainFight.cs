using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Report;

namespace Simulturn.Core.Assessment;

/// <summary>
/// One army an opponent may have, with its weight among the others.
/// </summary>
public readonly record struct ArmyVariant(Army Army, double Weight);

/// <summary>
/// An army of an opponent that is not known exactly: the upgrade levels known of the opponent
/// and the armies it may have, each with its weight. Where the variants come from is up to the
/// client; it is a guess, not a rule.
/// </summary>
public sealed record UncertainArmy(ImmutableDictionary<Upgrade, byte> UpgradeLevels, ImmutableArray<ArmyVariant> Variants);

/// <summary>
/// One outcome of a fight under uncertainty, with its weight among the others.
/// </summary>
public readonly record struct WeightedFight(FightReport Fight, double Weight);

/// <summary>
/// A fight on one hexagon whose armies are not all known: the known armies (the own one, a neutral
/// army) and per opponent, under its own player id, a weighted distribution of its army. Every
/// combination of the variants is fought through <see cref="Combat.Fight"/>, every army against
/// every other one as in a real turn, and weighs the product of the weights of its variants.
/// </summary>
public static class UncertainFight
{
    /// <summary>
    /// Every outcome with its weight. A variant without weight is left out, and so is an empty
    /// army: it does not fight.
    /// </summary>
    public static ImmutableArray<WeightedFight> Outcomes(GameSettings settings, IReadOnlyDictionary<string, Combatant> known, IReadOnlyDictionary<string, UncertainArmy> opponents)
    {
        List<(Dictionary<string, Combatant> Combatants, double Weight)> combinations =
        [
            (known.Where(x => !x.Value.Army.IsEmpty).ToDictionary(x => x.Key, x => x.Value), 1.0)
        ];
        foreach ((string opponent, UncertainArmy army) in opponents.OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            List<(Dictionary<string, Combatant> Combatants, double Weight)> extended = [];
            foreach ((Dictionary<string, Combatant> combatants, double weight) in combinations)
            {
                foreach (ArmyVariant variant in army.Variants)
                {
                    if (variant.Weight > 0)
                    {
                        extended.Add((With(combatants, opponent, variant.Army, army.UpgradeLevels), weight * variant.Weight));
                    }
                }
            }
            combinations = extended;
        }
        return [.. combinations.Select(x => new WeightedFight(Combat.Fight(settings, x.Combatants), x.Weight))];
    }

    /// <summary>
    /// The weighted mean of armies, every type rounded to whole units; empty without weight.
    /// </summary>
    public static Army Mean(IEnumerable<(Army Army, double Weight)> armies)
    {
        List<(Army Army, double Weight)> list = [.. armies];
        double weights = list.Sum(x => x.Weight);
        return weights <= 0 ? Army.Empty : Army.PerUnit(unit => (int)Math.Round(list.Sum(x => x.Army[unit] * x.Weight) / weights));
    }

    private static Dictionary<string, Combatant> With(Dictionary<string, Combatant> combatants, string opponent, Army army, ImmutableDictionary<Upgrade, byte> upgradeLevels)
    {
        Dictionary<string, Combatant> with = new(combatants);
        if (!army.IsEmpty)
        {
            with[opponent] = new Combatant() { Army = army, UpgradeLevels = upgradeLevels };
        }
        return with;
    }
}
