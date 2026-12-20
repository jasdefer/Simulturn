using System.Numerics;

namespace Simulturn.Core.Rules.Model;

public readonly struct Compound : IEquatable<Compound>, IAdditionOperators<Compound, Compound, Compound>
{
    public static readonly Compound Empty = new Compound();
    /// <summary>
    /// Produces circles
    /// </summary>
    public short Dome { get; init; }

    /// <summary>
    /// Produces Triangles
    /// </summary>
    public short Pyramid { get; init; }

    /// <summary>
    /// Produces squares
    /// </summary>
    public short Cube { get; init; }

    /// <summary>
    /// Produces dots and enables resource gathering
    /// </summary>
    public short Plane { get; init; }

    /// <summary>
    /// Provides spaces for units
    /// </summary>
    public short Axis { get; init; }

    public bool IsEmpty => Dome == 0 && Pyramid == 0 && Cube == 0 && Plane == 0 && Axis == 0;

    public int Sum() => Dome + Axis + Plane + Pyramid + Cube;

    public bool Equals(Compound other) =>
        Dome == other.Dome &&
        Pyramid == other.Pyramid &&
        Cube == other.Cube &&
        Plane == other.Plane &&
        Axis == other.Axis;

    public override bool Equals(object? obj) =>
        obj is Compound other && Equals(other);

    public override int GetHashCode() =>
        HashCode.Combine(Dome, Pyramid, Cube, Plane, Axis);

    public static bool operator ==(Compound left, Compound right) => left.Equals(right);
    public static bool operator !=(Compound left, Compound right) => !left.Equals(right);

    public static Compound operator +(Compound a, Compound b) =>
        new Compound()
        {
            Dome = (short)(a.Dome + b.Dome),
            Pyramid = (short)(a.Pyramid + b.Pyramid),
            Cube = (short)(a.Cube + b.Cube),
            Plane = (short)(a.Plane + b.Plane),
            Axis = (short)(a.Axis + b.Axis)
        };

    public static Compound operator -(Compound a, Compound b) =>
        new Compound()
        {
            Dome = (short)(a.Dome - b.Dome),
            Pyramid = (short)(a.Pyramid - b.Pyramid),
            Cube = (short)(a.Cube - b.Cube),
            Plane = (short)(a.Plane - b.Plane),
            Axis = (short)(a.Axis - b.Axis)
        };

    public static int operator *(Compound a, Compound b) =>
        a.Dome * b.Dome +
        a.Pyramid * b.Pyramid +
        a.Cube * b.Cube +
        a.Plane * b.Plane +
        a.Axis * b.Axis;

    public static Compound operator *(int a, Compound b) =>
        new Compound()
        {
            Dome = (short)(a * b.Dome),
            Pyramid = (short)(a * b.Pyramid),
            Cube = (short)(a * b.Cube),
            Plane = (short)(a * b.Plane),
            Axis = (short)(a * b.Axis)
        };

    public static Compound operator -(Compound compound)
        => -1 * compound;

    public override string ToString() =>
        $"Plane: {Plane}, Axis: {Axis}, Dome: {Dome}, Pyramid: {Pyramid}, Cube: {Cube}";

    public string ToCompactString() =>
        $"{(Plane != 0 ? $"⬒: {Plane}, " : "")}{(Axis != 0 ? $"⤢: {Axis}, " : "")}{(Dome != 0 ? $"⊙: {Dome}, " : "")}{(Pyramid != 0 ? $"⛛: {Pyramid}, " : "")}{(Cube != 0 ? $"🧊: {Cube}" : "")}";

    public short this[Building building] => building switch
    {
        Building.Plane => Plane,
        Building.Axis => Axis,
        Building.Dome => Dome,
        Building.Pyramid => Pyramid,
        Building.Cube => Cube,
        _ => throw new ArgumentOutOfRangeException(nameof(building), building, null)
    };

    public static Compound FromBuilding(Building building, short count)
    {
        return building switch
        {
            Building.Plane => new Compound() { Plane = count },
            Building.Axis => new Compound() { Axis = count },
            Building.Dome => new Compound() { Dome = count },
            Building.Pyramid => new Compound() { Pyramid = count },
            Building.Cube => new Compound() { Cube = count },
            _ => throw new ArgumentOutOfRangeException(nameof(building), building, null)
        };
    }

    /// <summary>
    /// The compound with the count the function gives for every building type.
    /// </summary>
    public static Compound PerBuilding(Func<Building, int> count)
    {
        return new Compound()
        {
            Plane = (short)count(Building.Plane),
            Axis = (short)count(Building.Axis),
            Dome = (short)count(Building.Dome),
            Pyramid = (short)count(Building.Pyramid),
            Cube = (short)count(Building.Cube)
        };
    }
}