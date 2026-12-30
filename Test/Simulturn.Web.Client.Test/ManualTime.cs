namespace Simulturn.Web.Client.Test;

/// <summary>
/// A time that passes only when the test says so. Whoever waits is woken at once, or, while the waits
/// are held, by <see cref="EndWaits"/>.
/// </summary>
internal sealed class ManualTime : TimeProvider
{
    private readonly List<Action> _held = [];
    private long _now;

    public bool HoldsWaits { get; set; }

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public void Pass(TimeSpan time) => _now += time.Ticks;

    public void EndWaits()
    {
        foreach (Action wake in _held)
        {
            wake();
        }
        _held.Clear();
    }

    public override long GetTimestamp() => _now;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        if (HoldsWaits)
        {
            _held.Add(() => callback(state));
        }
        else
        {
            callback(state);
        }
        return new Timer();
    }

    private sealed class Timer : ITimer
    {
        public bool Change(TimeSpan dueTime, TimeSpan period) => false;

        public void Dispose()
        {
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
