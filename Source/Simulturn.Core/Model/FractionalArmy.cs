namespace Simulturn.Core.Model;

/// <summary>
/// Units per type in fractions. The fight rule computes with it and rounds once at the end;
/// nothing in the game state holds a fraction of a unit.
/// </summary>
public readonly record struct FractionalArmy
{
    public static readonly FractionalArmy Empty = new FractionalArmy();
    public double Triangle { get; init; }
    public double Circle { get; init; }
    public double Square { get; init; }
    public double Dot { get; init; }

    public double Total => Triangle + Circle + Square + Dot;

    public double this[Unit unit] => unit switch
    {
        Unit.Dot => Dot,
        Unit.Triangle => Triangle,
        Unit.Circle => Circle,
        Unit.Square => Square,
        _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, null)
    };

    public static FractionalArmy operator +(FractionalArmy a, FractionalArmy b) =>
        new()
        {
            Triangle = a.Triangle + b.Triangle,
            Circle = a.Circle + b.Circle,
            Square = a.Square + b.Square,
            Dot = a.Dot + b.Dot
        };

    /// <summary>
    /// The amount the function gives for every unit type.
    /// </summary>
    public static FractionalArmy PerUnit(Func<Unit, double> amount)
    {
        return new FractionalArmy()
        {
            Triangle = amount(Unit.Triangle),
            Circle = amount(Unit.Circle),
            Square = amount(Unit.Square),
            Dot = amount(Unit.Dot)
        };
    }

    public static FractionalArmy Of(Army army) => PerUnit(unit => army[unit]);
}
