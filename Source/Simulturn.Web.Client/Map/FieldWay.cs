using Simulturn.Core.Rules.Model;

namespace Simulturn.Web.Client.Map;

/// <summary>
/// The way from one field to another. Whatever lies between two fields lies on one: an arrow, a tip.
/// </summary>
public readonly record struct FieldWay(Hexagon From, Hexagon To)
{
    /// <summary>
    /// What the page calls the arrow on this way: with it the pen finds the one it draws (<c>data-order</c>).
    /// </summary>
    public string Name => $"{From.X},{From.Y}>{To.X},{To.Y}";

    /// <summary>
    /// Whether one of the ways leads back over the same edge. What lies on the two keeps to its right then.
    /// </summary>
    public bool SharesEdge(IEnumerable<FieldWay> ways) => ways.Contains(new FieldWay(To, From));
}
