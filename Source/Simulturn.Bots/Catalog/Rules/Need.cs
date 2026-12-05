using Simulturn.Core.Model;

namespace Simulturn.Bots.Catalog.Rules;

/// <summary>
/// What the <see cref="RuleBot"/> lacks in a turn. <see cref="Economy.Needs"/> gives them in the
/// order they are paid in; <see cref="Purchasing.Order"/> orders them.
/// </summary>
internal union Need(SpaceNeed, PlaneNeed, DotNeed)
{
    public override string ToString() => Value?.ToString() ?? nameof(Need);
}

/// <summary>
/// Axes, so that the space lasts until a new one gives its space.
/// </summary>
internal sealed record SpaceNeed(int Axes);

/// <summary>
/// A plane on a hexagon on which a dot of the player waits to harvest.
/// </summary>
internal sealed record PlaneNeed(Hexagon Hexagon);

/// <summary>
/// Dots trained on a hexagon with a plane.
/// </summary>
internal sealed record DotNeed(Hexagon Hexagon, int Count);
