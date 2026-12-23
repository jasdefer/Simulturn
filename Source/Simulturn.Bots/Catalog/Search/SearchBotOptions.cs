namespace Simulturn.Bots.Catalog.Search;

/// <summary>
/// How much the <see cref="SearchBot"/> computes. The budget is counted in turns played ahead,
/// never in time, so that a game can be played again.
/// </summary>
public sealed record SearchBotOptions
{
    /// <summary>
    /// The turns every strategy is played ahead. Zero plays the default strategy without a search.
    /// </summary>
    public int Horizon { get; init; } = 15;
}
