using Simulturn.Bots;

namespace Simulturn.Lab.Learning;

/// <summary>
/// How long and how the lab learns the numbers of a strategy. The same options on the same engine
/// give the same numbers, whatever the number of threads.
/// </summary>
public sealed record LearningOptions
{
    /// <summary>
    /// How often the numbers move. Every round plays its games with the numbers of the round before.
    /// </summary>
    public int Rounds { get; init; } = 60;

    public int GamesPerRound { get; init; } = 6000;

    /// <summary>
    /// After so many rounds the numbers are kept as a candidate, and later rounds play against them too.
    /// </summary>
    public int RoundsPerCandidate { get; init; } = 10;

    /// <summary>
    /// The maps on which every candidate plays every other one at the end, each with both seat orders.
    /// </summary>
    public int FinalMaps { get; init; } = 200;

    /// <summary>
    /// The seed of everything the learning rolls.
    /// </summary>
    public int Seed { get; init; } = 1;

    /// <summary>
    /// The games played at the same time, 0 for one per core.
    /// </summary>
    public int Threads { get; init; }

    /// <summary>
    /// Where a game ends without a winner. Bots that play by a strategy alone rarely need long.
    /// </summary>
    public MatchLimits Limits { get; init; } = new() { MaxTurns = 250 };
}
