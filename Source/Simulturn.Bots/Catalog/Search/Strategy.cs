namespace Simulturn.Bots.Catalog.Search;

/// <summary>
/// What a player is after, in a few values. <see cref="Steward"/> turns it into the orders of a
/// turn; <see cref="SearchBot"/> compares strategies by playing them ahead.
/// </summary>
internal sealed record Strategy
{
    /// <summary>
    /// The number of hexagons with a plane the player wants to live on.
    /// </summary>
    public int Fields { get; init; } = 1;

    /// <summary>
    /// The training buildings the player orders before it fills up its harvesters.
    /// </summary>
    public int EarlyTrainingBuildings { get; init; }

    /// <summary>
    /// The most dots the player trains, whatever its fields could take. A low limit turns all
    /// matter into an early army.
    /// </summary>
    public int DotLimit { get; init; } = int.MaxValue;

    /// <summary>
    /// How many times the strength of the defenders an army needs before it attacks. Infinity never attacks.
    /// </summary>
    public double AttackRatio { get; init; } = 1.3;

    /// <summary>
    /// Whether the player researches where it pays.
    /// </summary>
    public bool Research { get; init; } = true;

    /// <summary>
    /// Whether the player keeps its training buildings equally busy instead of answering the army
    /// of its opponents. It is what the bot assumes of an opponent whose units it does not see.
    /// </summary>
    public bool Spread { get; init; }
}
