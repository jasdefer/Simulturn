using System.Reflection;
using Simulturn.Bots.Catalog.Search;

namespace Simulturn.Lab.Learning;

/// <summary>
/// A number of a <see cref="Strategy"/> the lab can learn: the property that holds it, the range
/// it lies in, and a step that makes a difference one can feel.
/// </summary>
public sealed class StrategyNumber
{
    private readonly PropertyInfo _property;

    public StrategyNumber(string name, double lowest, double highest, double step)
    {
        _property = typeof(Strategy).GetProperty(name) ?? throw new ArgumentException($"A strategy has no number named {name}.", nameof(name));
        if (_property.PropertyType != typeof(int) && _property.PropertyType != typeof(double))
        {
            throw new ArgumentException($"{name} is no number.", nameof(name));
        }
        Lowest = lowest;
        Highest = highest;
        Step = step;
    }

    public string Name => _property.Name;

    public double Lowest { get; }

    public double Highest { get; }

    public double Step { get; }

    /// <summary>Whether the strategy counts something; between two whole numbers it plays the nearer one.</summary>
    public bool IsWhole => _property.PropertyType == typeof(int);

    /// <summary>
    /// The number of the strategy, brought into the range.
    /// </summary>
    public double Read(Strategy strategy)
    {
        return Math.Clamp(Convert.ToDouble(_property.GetValue(strategy), System.Globalization.CultureInfo.InvariantCulture), Lowest, Highest);
    }

    /// <summary>
    /// The strategy with the numbers in place of its own, one per entry of <paramref name="numbers"/>.
    /// </summary>
    public static Strategy Write(Strategy strategy, IReadOnlyList<StrategyNumber> numbers, IReadOnlyList<double> values)
    {
        // A copy first: the properties can only be set while an object is created, reflection sets them on the new one.
        Strategy written = strategy with { };
        for (int i = 0; i < numbers.Count; i++)
        {
            StrategyNumber number = numbers[i];
            double value = Math.Clamp(values[i], number.Lowest, number.Highest);
            number._property.SetValue(written, number.IsWhole ? (object)(int)Math.Round(value) : value);
        }
        return written;
    }
}
