namespace Simulturn.Bots.Catalog.Search;

/// <summary>
/// What an intent is worth, on the scale of <see cref="Rollout"/>: one value for everything the
/// opponents may do.
/// </summary>
internal sealed record Valuation(ImmutableArray<double> Values)
{
    /// <summary>
    /// How much worse than another intent this one may be in a single case and still be called safe.
    /// </summary>
    private const double Slack = 0.02;

    /// <summary>
    /// Half the average and half the worst case.
    /// </summary>
    public double Total { get; } = (Values.Min() + Values.Average()) / 2;

    /// <summary>
    /// Whether no case is clearly worse than with the other intent.
    /// </summary>
    public bool IsSafeAgainst(Valuation other)
    {
        return Values.Zip(other.Values).All(x => x.First >= x.Second - Slack);
    }
}
