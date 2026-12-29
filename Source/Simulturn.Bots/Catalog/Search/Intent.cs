using Simulturn.Core.Rules.Model;

namespace Simulturn.Bots.Catalog.Search;

/// <summary>
/// How a player goes on from a state: the strategy it plays by, and what a bot that plays ahead
/// tries out beside it for the next turns. <see cref="Steward"/> does the latter whatever the
/// strategy says.
/// </summary>
internal sealed record Intent(Strategy Strategy)
{
    /// <summary>
    /// Where the main army goes in this one turn, the hexagon it stands on or one next to it.
    /// </summary>
    public Hexagon? March { get; init; }

    /// <summary>
    /// Where the main army is headed, and for how many turns. On its way it goes around whatever beats it.
    /// </summary>
    public (Hexagon Hexagon, int Turns)? Goal { get; init; }

    /// <summary>
    /// The type of fighting unit the player trains, and for how many turns.
    /// </summary>
    public (Unit Unit, int Turns)? Training { get; init; }

    /// <summary>
    /// Whether there is nothing beside the strategy.
    /// </summary>
    public bool IsPlain => March is null && Goal is null && Training is null;

    /// <summary>
    /// What is left of it a turn later.
    /// </summary>
    public Intent Next()
    {
        if (IsPlain)
        {
            return this;
        }
        return this with
        {
            March = null,
            Goal = Goal is { Turns: > 1 } goal ? goal with { Turns = goal.Turns - 1 } : null,
            Training = Training is { Turns: > 1 } training ? training with { Turns = training.Turns - 1 } : null
        };
    }
}
