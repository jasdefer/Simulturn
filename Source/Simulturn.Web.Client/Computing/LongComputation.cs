namespace Simulturn.Web.Client.Computing;

/// <summary>
/// Where the browser computes what takes long, which is everything bots play. Whoever needs it awaits
/// the result and knows nothing of where and how long it is computed.
/// Today that is the only thread of the browser: the page stands still meanwhile, so what it shows has
/// to be drawn before.
/// </summary>
public static class LongComputation
{
    // Long enough for the browser to draw the page once, on a slow device too.
    private static readonly TimeSpan _untilDrawn = TimeSpan.FromMilliseconds(50);

    public static async Task<T> Run<T>(Func<T> compute, TimeProvider clock)
    {
        await Task.Delay(_untilDrawn, clock);
        return compute();
    }

    public static async Task Run(Action compute, TimeProvider clock)
    {
        await Task.Delay(_untilDrawn, clock);
        compute();
    }
}
