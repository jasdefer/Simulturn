using Simulturn.Core.Assessment;
using Simulturn.Core.Engine;
using Simulturn.Core.Model;
using Simulturn.Core.Model.Report;

namespace Simulturn.Bots.Catalog.Rules;

/// <summary>
/// Units of opponents as far as the player can tell: the dots that harvest on a hexagon of an
/// opponent with a plane, and the rest, taken for fighting units.
/// </summary>
internal readonly record struct Opponents(int Fighters, int Dots)
{
    public int Total => Fighters + Dots;

    public static Opponents operator +(Opponents left, Opponents right)
    {
        return new Opponents(left.Fighters + right.Fighters, left.Dots + right.Dots);
    }
}

/// <summary>
/// What may stand on a hexagon at the end of the turn besides the own army: the neutral army
/// there, which never moves, and the units of opponents that can reach it.
/// </summary>
internal readonly record struct Opposition(Army Neutral, Opponents Opponents)
{
    public bool IsEmpty => Neutral.IsEmpty && Opponents.Total <= 0;
}

/// <summary>
/// A fight on a hexagon as far as the player can tell. A neutral army is known from the settings.
/// The sight shows only the number of units of an opponent, not their types: the bot fights every
/// composition of <see cref="Compositions"/>, weighed by what it expects from its last fights and
/// the training buildings it knows; it assumes no upgrades of an
/// opponent. Every side fights every other one, as in <see cref="Combat.Fight"/>.
/// </summary>
internal static class FightForecast
{
    private const string Estimate = "Estimate";

    public static Opposition At(Situation situation, Hexagon hexagon)
    {
        return new Opposition(situation.NeutralArmy(hexagon), situation.OpponentsReaching(hexagon));
    }

    /// <summary>
    /// What is left of the army, weighed over the compositions of the opponents.
    /// </summary>
    public static Army Survivors(Situation situation, Army army, Opposition opposition)
    {
        if (opposition.IsEmpty)
        {
            return army;
        }
        string player = situation.View.PlayerId;
        return Expected(Fights(situation, army, opposition).Select(x => (army - x.Fight.Losses[player], x.Weight)));
    }

    /// <summary>
    /// The fight against every composition of the opponents, with its weight.
    /// </summary>
    public static IEnumerable<(FightReport Fight, double Weight)> Fights(Situation situation, Army army, Opposition opposition)
    {
        Army dots = Army.FromUnit(Unit.Dot, (short)opposition.Opponents.Dots);
        foreach (ArmyVariant variant in Compositions.Weighted(opposition.Opponents.Fighters, Compositions.Expected(situation.KnownOpponents, opposition.Opponents.Fighters, situation.OpponentTrainingSlots)))
        {
            Dictionary<string, Combatant> combatants = new()
            {
                { situation.View.PlayerId, new Combatant() { Army = army, UpgradeLevels = situation.Player.UpgradeLevels } }
            };
            if (!opposition.Neutral.IsEmpty)
            {
                combatants.Add(Neutral.Id, new Combatant() { Army = opposition.Neutral });
            }
            Army opponents = variant.Army + dots;
            if (!opponents.IsEmpty)
            {
                combatants.Add(Estimate, new Combatant() { Army = opponents });
            }
            yield return (Combat.Fight(situation.Settings, combatants), variant.Weight);
        }
    }

    /// <summary>
    /// The balance of a fight of the army against every variant of the opponents: the units the
    /// army keeps minus the units the opponents keep, so that a lost fight shows how badly it is
    /// lost. Variants that weigh nothing are left out.
    /// </summary>
    public static IEnumerable<(int Balance, double Weight)> Balances(Situation situation, Army army, IEnumerable<ArmyVariant> opponents)
    {
        string player = situation.View.PlayerId;
        foreach (ArmyVariant variant in opponents.Where(x => x.Weight > 0))
        {
            int balance = army.Total - variant.Army.Total;
            if (!variant.Army.IsEmpty)
            {
                FightReport fight = Combat.Fight(situation.Settings, new Dictionary<string, Combatant>()
                {
                    { player, new Combatant() { Army = army, UpgradeLevels = situation.Player.UpgradeLevels } },
                    { Estimate, new Combatant() { Army = variant.Army } }
                });
                balance = army.Total - fight.Losses[player].Total - (variant.Army.Total - fight.Losses[Estimate].Total);
            }
            yield return (balance, variant.Weight);
        }
    }

    /// <summary>
    /// The weighted mean of armies, every type rounded to whole units.
    /// </summary>
    public static Army Expected(IEnumerable<(Army Army, double Weight)> armies)
    {
        List<(Army Army, double Weight)> list = [.. armies];
        double weights = list.Sum(x => x.Weight);
        return weights <= 0 ? Army.Empty : Army.PerUnit(unit => (int)Math.Round(list.Sum(x => x.Army[unit] * x.Weight) / weights));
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
