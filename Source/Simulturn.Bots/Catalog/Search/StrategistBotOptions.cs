namespace Simulturn.Bots.Catalog.Search;

/// <summary>
/// How deep the <see cref="StrategistBot"/> looks ahead and what it plays by.
/// </summary>
public sealed record StrategistBotOptions
{
    /// <summary>
    /// The turns every candidate is played ahead. Fewer are faster, zero plays the strategy without
    /// looking ahead; more are slower and no better, since what lies further ahead is guessed. It is
    /// counted in turns and never in time, so that a game can be played again.
    /// </summary>
    public int Horizon { get; init; } = 10;

    /// <summary>
    /// The strategy the bot plays by and assumes of its opponents, null for the one of
    /// <see cref="LearnedStrategies"/> that fits the map.
    /// </summary>
    public Strategy? Strategy { get; init; }
}
