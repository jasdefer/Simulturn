namespace Simulturn.Bots.Catalog.Rules;

/// <summary>
/// The order in which the <see cref="RuleBot"/> hands its targets to its armies.
/// </summary>
public enum TargetOrder
{
    /// <summary>
    /// By kind: own hexagons to defend, armies of opponents, neutral guards on hexagons worth a
    /// plane, buildings of opponents, and only without a known building a hexagon to explore.
    /// Within a kind the nearest first.
    /// </summary>
    Fixed,

    /// <summary>
    /// By the matter a fight there is worth, as the forecast with the whole nearest army has it:
    /// what falls of everybody else, the buildings destroyed, what an own hexagon keeps that is
    /// defended and the harvest a cleared hexagon gives during the construction of a plane, minus
    /// what the army loses. A target that costs more than it gains is left out.
    /// </summary>
    Matter
}
