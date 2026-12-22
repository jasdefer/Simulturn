namespace Simulturn.Bots.Catalog.Search;

/// <summary>
/// How much the <see cref="SearchBot"/> computes per turn and what it does beside the search. A
/// variant is another set of these values and its own line in the <see cref="BotCatalog"/>.
/// </summary>
public sealed record SearchBotOptions
{
    /// <summary>
    /// The number of games the bot plays on in its head per turn to compare plans. It is a
    /// number and not a time, so that the same seed plays the same game on every machine.
    /// </summary>
    public int Playouts { get; init; } = 300;

    /// <summary>
    /// The number of turns every such game is played on.
    /// </summary>
    public int Horizon { get; init; } = 40;

    /// <summary>
    /// How much better than the plan it follows, in matter, another plan must be for the bot to
    /// change to it. It keeps the bot from going back and forth between plans that are the same.
    /// </summary>
    public double Margin { get; init; } = 100;

    /// <summary>
    /// The turns an attack may wait before it leaves, for the bot to compare with leaving now.
    /// </summary>
    public ImmutableArray<int> Delays { get; init; } = [4, 8];

    /// <summary>
    /// Whether the bot builds a training building of every fighting type, so that an opponent
    /// cannot tell from its buildings what it trains.
    /// </summary>
    public bool Decoy { get; init; } = true;

    /// <summary>
    /// Whether a dot goes to watch the nearest opponent.
    /// </summary>
    public bool Scout { get; init; } = true;

    /// <summary>
    /// The turns the bot waits after it lost its scout before it sends the next one.
    /// </summary>
    public int ScoutPause { get; init; } = 20;
}
