using System.Collections.Immutable;
using Simulturn.Core.Rules.Model;

namespace Simulturn.Web.Client.GameTable;

/// <summary>
/// The keys that send the units of the chosen field to a neighbor. They lie on the keyboard around
/// each other as the neighbors lie around the field.
/// </summary>
public static class MoveKeys
{
    // Hexagon.Directions starts to the right and turns counterclockwise on the screen.
    private static readonly ImmutableArray<(Hexagon Direction, char Key)> _keys = [.. Hexagon.Directions.Zip("KIUHNM")];

    /// <summary>
    /// The step to the neighbor of a key, or null for a key of something else.
    /// </summary>
    /// <param name="code">The place of the key on the keyboard, whatever letter the layout gives it.</param>
    public static Hexagon? OfKey(string code)
    {
        foreach ((Hexagon direction, char key) in _keys)
        {
            if (code == $"Key{key}")
            {
                return direction;
            }
        }
        return null;
    }

    /// <summary>
    /// The six neighbors of a field, on the map or not, each with its key.
    /// </summary>
    public static IEnumerable<(Hexagon Neighbor, char Key)> Around(Hexagon hexagon)
    {
        return _keys.Select(place => (hexagon + place.Direction, place.Key));
    }
}
