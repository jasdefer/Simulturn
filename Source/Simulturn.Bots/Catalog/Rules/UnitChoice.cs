using Simulturn.Core.Assessment;
using Simulturn.Core.Engine;
using Simulturn.Core.Extensions;
using Simulturn.Core.Model;
using Simulturn.Core.Model.Commands;

namespace Simulturn.Bots.Catalog.Rules;

/// <summary>
/// A fighting type with what one training round of it is worth to the army: the balance of the
/// fight against the worst composition the opponent may have, and the mean over all of them.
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
/// (<see cref="Compositions"/>). A type is worth the balance of the fight against the worst of
/// these compositions, the mean over them where that is equal. The worst counts first: the mix of
/// an opponent changes slowly, so an army that loses to one composition loses to it again and
/// again; on average a pure army would look best, as the exponent rewards mass. Without knowing
/// the opponent a mixed army comes out on top, against a known opponent its counter.
/// </summary>
internal static class UnitChoice
{
    private static readonly ImmutableArray<Unit> _fighters = [.. Enum.GetValues<Unit>().Where(x => x != Unit.Dot)];

    /// <summary>
    /// The fighting types, the most valuable first; equal values are rolled.
    /// </summary>
    public static ImmutableArray<UnitValue> Ranked(Situation situation, CommandsBuilder commands, Random random)
    {
        Army own = OwnFighters(situation, commands);
        Compound buildings = Situation.Ordered(situation.Player.Compounds.Keys.Union(situation.Player.Constructions.Keys.Select(x => x.Hexagon)))
            .Select(x => situation.Buildings(x, commands))
            .Sum();
        Army slots = Occupancy.TrainingSlots(buildings) with { Dot = 0 };
        int round = Math.Max(1, slots.Total);
        int size = own.Total + round;
        ImmutableArray<ArmyVariant> opponents = Compositions.Weighted(size, Compositions.Expected(situation.KnownOpponents, size, situation.OpponentTrainingSlots));
        return [.. _fighters
            .Select(unit => (Value: Value(situation, unit, own.AddUnit(unit, (short)round), opponents), Roll: random.Next()))
            .OrderByDescending(x => x.Value)
            .ThenBy(x => x.Roll)
            .Select(x => x.Value)];
    }

    private static UnitValue Value(Situation situation, Unit unit, Army army, ImmutableArray<ArmyVariant> opponents)
    {
        List<(int Balance, double Weight)> balances = [.. FightForecast.Balances(situation, army, opponents)];
        return new UnitValue(unit, balances.Min(x => x.Balance), balances.Sum(x => x.Balance * x.Weight) / balances.Sum(x => x.Weight));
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
