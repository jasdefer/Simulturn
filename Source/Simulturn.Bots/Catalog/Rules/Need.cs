using Simulturn.Core.Model;

namespace Simulturn.Bots.Catalog.Rules;

/// <summary>
/// What the <see cref="RuleBot"/> lacks in a turn. <see cref="Economy.Needs"/> gives them in the
/// order they are paid in; <see cref="Purchasing.Order"/> orders them.
/// </summary>
internal union Need(SpaceNeed, PlaneNeed, ReserveNeed, DotNeed, FighterNeed, TrainingBuildingNeed)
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
/// Matter kept back for the next plane, so that the bot can claim a hexagon once its own run
/// out. Every order after it leaves this much.
/// </summary>
internal sealed record ReserveNeed(int Matter);

/// <summary>
/// Dots trained on a hexagon with a plane.
/// </summary>
internal sealed record DotNeed(Hexagon Hexagon, int Count);

/// <summary>
/// Fighting units of one type trained in the free buildings of a hexagon.
/// </summary>
internal sealed record FighterNeed(Hexagon Hexagon, Unit Unit, int Count);

/// <summary>
/// Another training building, because the ones there cannot spend what comes in.
/// </summary>
internal sealed record TrainingBuildingNeed(Building Building);
