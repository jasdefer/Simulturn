using Simulturn.Core.Rules.Model;

namespace Simulturn.Bots.Catalog.Rules;

/// <summary>
/// What the <see cref="RuleBot"/> lacks in a turn. <see cref="Economy.Needs"/> gives them in the
/// order they are paid in; <see cref="Purchasing.Order"/> orders them.
/// </summary>
internal union Need(SpaceNeed, PlaneNeed, DotNeed, FighterNeed, TrainingBuildingNeed)
{
    /// <summary>
    /// Whether the need may spend the matter kept back for the next plane (<see cref="Plan.Reserve"/>).
    /// What the economy cannot go on without may; everything else leaves it.
    /// </summary>
    public bool MayUseReserve => Value switch
    {
        SpaceNeed => true,
        PlaneNeed => true,
        DotNeed => false,
        FighterNeed => false,
        TrainingBuildingNeed => false,
        _ => throw new InvalidOperationException("The need holds no value.")
    };

    /// <summary>
    /// Whether the bot saves for the need: when the matter does not pay it, nothing after it is ordered.
    /// </summary>
    public bool IsSavedFor => Value switch
    {
        SpaceNeed => true,
        PlaneNeed => true,
        DotNeed => false,
        FighterNeed => false,
        TrainingBuildingNeed => false,
        _ => throw new InvalidOperationException("The need holds no value.")
    };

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

/// <summary>
/// Fighting units of one type trained in the free buildings of a hexagon.
/// </summary>
internal sealed record FighterNeed(Hexagon Hexagon, Unit Unit, int Count);

/// <summary>
/// Another training building, because the ones there cannot spend what comes in.
/// </summary>
internal sealed record TrainingBuildingNeed(Building Building);
