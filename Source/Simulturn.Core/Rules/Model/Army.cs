using System.Numerics;
using System.Runtime.CompilerServices;

namespace Simulturn.Core.Rules.Model;

public readonly struct Army : IEquatable<Army>, IAdditionOperators<Army, Army, Army>
{
    public static readonly Army Empty = new Army();
    public short Triangle { get; init; }
    public short Circle { get; init; }
    public short Square { get; init; }
    public short Dot { get; init; }

    public bool IsEmpty => Triangle == 0 && Circle == 0 && Square == 0 && Dot == 0;
    public int Total => Triangle + Circle + Square + Dot;

    public bool Equals(Army other) =>
        Triangle == other.Triangle &&
        Circle == other.Circle &&
        Square == other.Square &&
        Dot == other.Dot;

    public override bool Equals(object? obj) =>
        obj is Army other && Equals(other);

    public override int GetHashCode() =>
        HashCode.Combine(Triangle, Circle, Square, Dot);

    public static bool operator ==(Army left, Army right) => left.Equals(right);
    public static bool operator !=(Army left, Army right) => !left.Equals(right);

    public static Army operator +(Army a, Army b) =>
        new()
        {
            Triangle = (short)(a.Triangle + b.Triangle),
            Circle = (short)(a.Circle + b.Circle),
            Square = (short)(a.Square + b.Square),
            Dot = (short)(a.Dot + b.Dot)
        };

    public static Army operator +(int a, Army b) =>
        new()
        {
            Triangle = (short)(a + b.Triangle),
            Circle = (short)(a + b.Circle),
            Square = (short)(a + b.Square),
            Dot = (short)(a + b.Dot)
        };

    public static Army operator -(Army a, Army b) =>
        new()
        {
            Triangle = (short)(a.Triangle - b.Triangle),
            Circle = (short)(a.Circle - b.Circle),
            Square = (short)(a.Square - b.Square),
            Dot = (short)(a.Dot - b.Dot)
        };

    public static int operator *(Army a, Army b) =>
        a.Dot * b.Dot +
        a.Circle * b.Circle +
        a.Triangle * b.Triangle +
        a.Square * b.Square;

    public static Army operator *(int a, Army b) =>
        new Army()
        {
            Triangle = (short)(a * b.Triangle),
            Circle = (short)(a * b.Circle),
            Square = (short)(a * b.Square),
            Dot = (short)(a * b.Dot)
        };

    public static Army operator -(Army army)
        => -1 * army;

    public override string ToString() =>
        $"Triangles: {Triangle}, Circles: {Circle}, Squares: {Square}, Dots: {Dot}";

    public string ToCompactString() =>
        $"{(Triangle != 0 ? $"△: {Triangle}, " : "")}{(Circle != 0 ? $"○: {Circle}, " : "")}{(Square != 0 ? $"□: {Square}, " : "")}{(Dot != 0 ? $"•: {Dot}" : "")}";

    public short this[Unit unit] => unit switch
    {
        Unit.Dot => Dot,
        Unit.Triangle => Triangle,
        Unit.Circle => Circle,
        Unit.Square => Square,
        _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, null)
    };

    public Army AddUnit(Unit unit, short count)
    {
        return unit switch
        {
            Unit.Dot => this with { Dot = (short)(Dot + count) },
            Unit.Triangle => this with { Triangle = (short)(Triangle + count) },
            Unit.Circle => this with { Circle = (short)(Circle + count) },
            Unit.Square => this with { Square = (short)(Square + count) },
            _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, null)
        };
    }

    public static Army FromUnit(Unit unit, short count)
    {
        return unit switch
        {
            Unit.Dot => new Army() { Dot = count },
            Unit.Triangle => new Army() { Triangle = count },
            Unit.Circle => new Army() { Circle = count },
            Unit.Square => new Army() { Square = count },
            _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, null)
        };
    }

    /// <summary>
    /// The army with the count the function gives for every unit type.
    /// </summary>
    /// <remarks>
    /// Inlined because the search bot computes hundreds of thousands of fights: the compiler can
    /// then do without allocating the function of the caller.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Army PerUnit(Func<Unit, int> count)
    {
        return new Army()
        {
            Triangle = (short)count(Unit.Triangle),
            Circle = (short)count(Unit.Circle),
            Square = (short)count(Unit.Square),
            Dot = (short)count(Unit.Dot)
        };
    }

    /// <summary>
    /// The army times the factor in whole units, <paramref name="total"/> of them together, so that
    /// the mix is kept as well as whole units allow: every type is rounded down, and the types with
    /// the largest remainders give the units still missing, in the order of <see cref="Unit"/> when
    /// two are the same.
    /// </summary>
    /// <param name="total">The size of the army times the factor, rounded down or up to a whole number.</param>
    public Army ScaleToTotal(double factor, int total)
    {
        Army scaled = new()
        {
            Triangle = (short)Math.Floor(Triangle * factor),
            Circle = (short)Math.Floor(Circle * factor),
            Square = (short)Math.Floor(Square * factor),
            Dot = (short)Math.Floor(Dot * factor)
        };
        for (int missing = total - scaled.Total; missing > 0; missing--)
        {
            Unit next = default;
            double largest = double.MinValue;
            foreach (Unit unit in EnumValues.Units)
            {
                // Below zero for a type that already got its unit, so no type gets a second one.
                double remainder = this[unit] * factor - scaled[unit];
                if (remainder > largest)
                {
                    (next, largest) = (unit, remainder);
                }
            }
            scaled = scaled.AddUnit(next, 1);
        }
        return scaled;
    }

    /// <summary>
    /// The army times the factor, every unit type on its own rounded to the nearest whole unit,
    /// a half to the even one like <see cref="Math.Round(double)"/>.
    /// </summary>
    public Army ScaleAndRound(double factor)
    {
        return new Army()
        {
            Triangle = (short)Math.Round(Triangle * factor),
            Circle = (short)Math.Round(Circle * factor),
            Square = (short)Math.Round(Square * factor),
            Dot = (short)Math.Round(Dot * factor)
        };
    }

    public static Army Min(Army a, Army b)
    {
        return new Army()
        {
            Triangle = (short)Math.Min(a.Triangle, b.Triangle),
            Circle = (short)Math.Min(a.Circle, b.Circle),
            Square = (short)Math.Min(a.Square, b.Square),
            Dot = (short)Math.Min(a.Dot, b.Dot)
        };
    }
}