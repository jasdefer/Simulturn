using System.Globalization;

namespace Simulturn.Web.Client.Table;

/// <summary>
/// How a clock on the table tells a time: in whole seconds, the one that has begun not counted.
/// </summary>
public static class ClockTime
{
    public static int Seconds(TimeSpan time) => (int)time.TotalSeconds;

    /// <summary>
    /// Minutes and seconds, "1:42". An hour is sixty minutes, as on the dial.
    /// </summary>
    public static string Text(TimeSpan time)
    {
        int seconds = Seconds(time);
        return string.Create(CultureInfo.InvariantCulture, $"{seconds / 60}:{seconds % 60:00}");
    }

    /// <summary>
    /// How long a clock that shows one time waits for the next second, in whole milliseconds as a timer
    /// takes them. It counts from what is shown: a clock that was woken a moment too early still shows
    /// the old second, and by the time now alone it would wait past the next one.
    /// </summary>
    public static TimeSpan UntilNextSecond(TimeSpan shown, TimeSpan now)
    {
        double wait = (TimeSpan.FromSeconds(Seconds(shown) + 1) - now).TotalMilliseconds;
        return TimeSpan.FromMilliseconds(Math.Max(0, Math.Ceiling(wait)));
    }
}
