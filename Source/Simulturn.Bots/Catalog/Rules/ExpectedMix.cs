using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;

namespace Simulturn.Bots.Catalog.Rules;

/// <summary>
/// The shares of the fighting types an army of an opponent is expected to have; they add up to
/// one, or the mix is <see cref="None"/> when nothing is expected.
/// </summary>
internal readonly record struct ExpectedMix
{
    private readonly double _triangle;
    private readonly double _circle;
    private readonly double _square;

    private ExpectedMix(double triangle, double circle, double square)
    {
        _triangle = triangle;
        _circle = circle;
        _square = square;
    }

    /// <summary>
    /// Nothing is expected of the opponent.
    /// </summary>
    public static ExpectedMix None { get; } = new(0, 0, 0);

    public bool IsNone => _triangle <= 0 && _circle <= 0 && _square <= 0;

    public double this[Unit unit] => unit switch
    {
        Unit.Triangle => _triangle,
        Unit.Circle => _circle,
        Unit.Square => _square,
        Unit.Dot => 0,
        _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, null)
    };

    /// <summary>
    /// The shares of the fighting units of the army; dots are ignored.
    /// </summary>
    public static ExpectedMix Of(Army army)
    {
        double total = Combat.CounteringUnits.Sum(x => (double)army[x]);
        if (total <= 0)
        {
            return None;
        }
        return new ExpectedMix(army.Triangle / total, army.Circle / total, army.Square / total);
    }
}
