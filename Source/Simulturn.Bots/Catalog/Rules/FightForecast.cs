using Simulturn.Core.Assessment;
using Simulturn.Core.Rules.Model;

namespace Simulturn.Bots.Catalog.Rules;

/// <summary>
/// What may stand on a hexagon at the end of the turn besides the own army: the neutral army
/// there, which never moves, and the units of every opponent that can reach it.
/// </summary>
internal sealed record Opposition(Army Neutral, ImmutableDictionary<string, SightedUnits> Opponents)
{
    public bool IsEmpty => Neutral.IsEmpty && Opponents.Values.All(x => x.Total <= 0);
}

/// <summary>
/// A fight on a hexagon as far as the <see cref="RuleBot"/> can tell. A neutral army is known from
/// the settings. The sight shows only the number of units of an opponent, not their types: every
/// opponent fights in every composition the bot assumes and with the upgrades it knows
/// (<see cref="OpponentModel.ArmyOf"/>), as in a real turn every side against every other one
/// (<see cref="UncertainFight"/>), and the outcomes are weighed.
/// </summary>
internal static class FightForecast
{
    public static Opposition At(OpponentModel opponents, Hexagon hexagon)
    {
        return new Opposition(opponents.NeutralArmy(hexagon), opponents.Reaching(hexagon));
    }

    /// <summary>
    /// What is left of the army, the mean over the outcomes.
    /// </summary>
    public static Army Survivors(Situation situation, OpponentModel opponents, Army army, Opposition opposition)
    {
        if (opposition.IsEmpty)
        {
            return army;
        }
        string player = situation.View.PlayerId;
        return UncertainFight.Mean(Fights(situation, opponents, army, opposition).Select(x => (x.Fight.Survivors(player), x.Weight)));
    }

    /// <summary>
    /// Every outcome of the fight of the army against the opposition, with its weight.
    /// </summary>
    public static ImmutableArray<WeightedFight> Fights(Situation situation, OpponentModel opponents, Army army, Opposition opposition)
    {
        Dictionary<string, Combatant> known = new()
        {
            { situation.View.PlayerId, new Combatant() { Army = army, UpgradeLevels = situation.Player.UpgradeLevels } },
            { Neutral.Id, new Combatant() { Army = opposition.Neutral } }
        };
        Dictionary<string, UncertainArmy> uncertain = opposition.Opponents
            .Where(x => x.Value.Total > 0)
            .ToDictionary(x => x.Key, x => opponents.ArmyOf(x.Key, x.Value));
        return UncertainFight.Outcomes(situation.Settings, known, uncertain);
    }

    /// <summary>
    /// A part of the army with the given number of units, its types in the proportions of the
    /// army as far as whole units allow.
    /// </summary>
    public static Army Slice(Army army, int units)
    {
        int total = army.Total;
        if (units >= total)
        {
            return army;
        }
        if (units <= 0)
        {
            return Army.Empty;
        }
        List<(Unit Unit, double Exact)> shares = [.. Enum.GetValues<Unit>().Select(x => (x, (double)army[x] * units / total))];
        Army slice = Army.PerUnit(unit => (int)Math.Floor(shares.Single(x => x.Unit == unit).Exact));
        int left = units - slice.Total;
        foreach ((Unit unit, _) in shares.OrderByDescending(x => x.Exact - Math.Floor(x.Exact)).ThenBy(x => x.Unit).Take(left))
        {
            slice = slice.AddUnit(unit, 1);
        }
        return slice;
    }
}
