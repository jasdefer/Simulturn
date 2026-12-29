using System.Reflection;
using Simulturn.Bots.Catalog.Search;
using Simulturn.Lab.Learning;

namespace Simulturn.Lab.Test;

public sealed class StrategyNumbersTest
{
    /// <summary>
    /// What the learned strategies do not use: they send no lookout.
    /// </summary>
    private static readonly string[] _unused = [nameof(Strategy.DotsBeforeALookout)];

    [Test]
    public void EveryNumberOfAStrategy_IsLearned()
    {
        string[] numbers = [.. typeof(Strategy).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(x => x.PropertyType == typeof(int) || x.PropertyType == typeof(double))
            .Select(x => x.Name)];

        StrategyNumbers.All.Select(x => x.Name).ShouldBe(numbers.Except(_unused), ignoreOrder: true);
    }

    [Test]
    public void WrittenNumbers_AreReadAgain()
    {
        double[] values = [.. StrategyNumbers.All.Select(x => x.IsWhole ? Math.Ceiling(x.Lowest) : (x.Lowest + x.Highest) / 2)];

        Strategy strategy = StrategyNumber.Write(new Strategy(), StrategyNumbers.All, values);

        StrategyNumbers.All.Select(x => x.Read(strategy)).ShouldBe(values);
    }

    [Test]
    public void Writing_LeavesTheStrategyItStartsFromAlone()
    {
        Strategy basis = new() { Fields = 2, Spread = true };

        Strategy written = StrategyNumber.Write(basis, StrategyNumbers.All, [.. StrategyNumbers.All.Select(x => x.Highest)]);

        basis.ShouldBe(new Strategy() { Fields = 2, Spread = true });
        written.Fields.ShouldBe(4);
        written.Spread.ShouldBeTrue();
    }

    [Test]
    public void NumberOutsideItsRange_IsBroughtIntoIt()
    {
        StrategyNumber ratio = StrategyNumbers.All.Single(x => x.Name == nameof(Strategy.AttackRatio));

        ratio.Read(new Strategy() { AttackRatio = double.PositiveInfinity }).ShouldBe(ratio.Highest);
        StrategyNumber.Write(new Strategy(), [ratio], [-1]).AttackRatio.ShouldBe(ratio.Lowest);
    }
}
