using Simulturn.Core.Rules.Model;

namespace Simulturn.Web.Client.Drawing;

/// <summary>
/// The dice of a hand-drawn line. They follow from their seed alone, so a field drawn again looks
/// the same: nothing trembles when the map is rendered anew. <see cref="System.Random"/> promises
/// no fixed sequence across versions, and a hash code of the runtime changes with every start.
/// </summary>
public sealed class SketchRandom
{
    private uint _state;

    public SketchRandom(uint seed)
    {
        _state = seed;
    }

    /// <summary>
    /// The dice of one layer of a field. Every layer has its own, so drawing one more thing on a
    /// field leaves the lines of the others where they were.
    /// </summary>
    public static SketchRandom Of(Hexagon hexagon, int layer)
    {
        return new SketchRandom(Seed(hexagon.X, hexagon.Y, layer));
    }

    /// <summary>
    /// The dice of something that is drawn on no field.
    /// </summary>
    public static SketchRandom Of(string name)
    {
        return new SketchRandom(Seed([.. name.Select(character => (int)character)]));
    }

    /// <summary>
    /// The next value, from 0 up to but not including 1.
    /// </summary>
    public double Next()
    {
        unchecked
        {
            _state += 0x6D2B79F5;
            uint value = _state;
            value = (value ^ (value >> 15)) * (value | 1);
            value ^= value + (value ^ (value >> 7)) * (value | 61);
            return (value ^ (value >> 14)) / 4294967296.0;
        }
    }

    /// <summary>
    /// A value around zero, from minus half the spread up to half the spread.
    /// </summary>
    public double Around(double spread) => (Next() - 0.5) * spread;

    private static uint Seed(params ReadOnlySpan<int> values)
    {
        unchecked
        {
            uint hash = 2166136261;
            foreach (int value in values)
            {
                hash = (hash ^ (uint)value) * 16777619;
            }
            return hash;
        }
    }
}
