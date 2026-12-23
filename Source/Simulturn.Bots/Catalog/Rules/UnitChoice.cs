using Simulturn.Core.Assessment;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Extensions;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;

namespace Simulturn.Bots.Catalog.Rules;

/// <summary>
/// A fighting type with what one training round of it is worth to the army: the balance of the
/// fight against the worst composition an opponent may have, and the mean over all of them.
/// </summary>
internal readonly record struct UnitValue(Unit Unit, int Worst, double Mean) : IComparable<UnitValue>
{
    public int CompareTo(UnitValue other)
    {
        int worst = Worst.CompareTo(other.Worst);
        return worst != 0 ? worst : Mean.CompareTo(other.Mean);
    }
}

/// <summary>
/// Which fighting unit the <see cref="RuleBot"/> trains next, worked out with the engine instead
/// of a fixed mix: every type is added to the own army for one round of all its training slots,
/// and the army fights an opponent of the same size in every composition the bot expects of it
/// (<see cref="Compositions"/>), every opponent on its own. A type is worth the balance of the
/// fight against the worst of these compositions, the mean over them where that is equal. The
/// worst counts first: the mix of an opponent changes slowly, so an army that loses to one
/// composition loses to it again and again; on average a pure army would look best, as the
/// exponent rewards mass. Without knowing the opponent a mixed army comes out on top, against a
/// known opponent its counter.
/// </summary>
internal static class UnitChoice
{
    /// <summary>
    /// The fighting types, the most valuable first; equal values are rolled.
    /// </summary>
    public static ImmutableArray<UnitValue> Ranked(Situation situation, OpponentModel opponents, CommandsBuilder commands, Random random)
    {
        Army own = OwnFighters(situation, commands);
        Army slots = Occupancy.TrainingSlots(situation.AllBuildings(commands)) with { Dot = 0 };
        int round = Math.Max(1, slots.Total);
        int size = own.Total + round;
        return [.. Combat.CounteringUnits
            .Select(unit => (Value: Value(situation, opponents, unit, own.AddUnit(unit, (short)round), size), Roll: random.Next()))
            .OrderByDescending(x => x.Value)
            .ThenBy(x => x.Roll)
            .Select(x => x.Value)];
    }

    /// <summary>
    /// The balance of the army against every composition of every opponent: the units the army
    /// keeps minus the units the opponent keeps, so that a lost fight shows how badly it is lost.
    /// The mean weighs the compositions of an opponent and counts every opponent the same.
    /// </summary>
    private static UnitValue Value(Situation situation, OpponentModel opponents, Unit unit, Army army, int size)
    {
        string player = situation.View.PlayerId;
        Dictionary<string, Combatant> own = new() { { player, new Combatant() { Army = army, UpgradeLevels = situation.Player.UpgradeLevels } } };
        int worst = int.MaxValue;
        double mean = 0;
        foreach (string opponent in opponents.Opponents)
        {
            UncertainArmy uncertain = opponents.ArmyOf(opponent, new SightedUnits(size, 0));
            List<(int Balance, double Weight)> balances =
            [
                .. UncertainFight.Outcomes(situation.Settings, own, new Dictionary<string, UncertainArmy>() { { opponent, uncertain } })
                    .Select(x => (x.Fight.Survivors(player).Total - x.Fight.Survivors(opponent).Total, x.Weight))
            ];
            worst = Math.Min(worst, balances.Min(x => x.Balance));
            mean += balances.Sum(x => x.Balance * x.Weight) / balances.Sum(x => x.Weight);
        }
        return opponents.Opponents.IsEmpty ? new UnitValue(unit, 0, 0) : new UnitValue(unit, worst, mean / opponents.Opponents.Length);
    }

    /// <summary>
    /// The own fighting units: standing, in training and ordered this turn.
    /// </summary>
    private static Army OwnFighters(Situation situation, CommandsBuilder commands)
    {
        Army own = situation.Player.Armies.Values.Sum() + situation.Player.Trainings.Values.Sum() +
            commands.Commands.Values.Select(x => x.Training).Sum();
        return own with { Dot = 0 };
    }
}
