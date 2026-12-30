using Shouldly;
using Simulturn.Web.Client.Table;

namespace Simulturn.Web.Client.Test;

public sealed class ClockTimeTest
{
    [Test]
    [Arguments(0, "0:00")]
    [Arguments(9.999, "0:09")]
    [Arguments(102, "1:42")]
    [Arguments(3725, "62:05")]
    public void Text_IsMinutesAndWholeSeconds(double seconds, string expected)
    {
        ClockTime.Text(TimeSpan.FromSeconds(seconds)).ShouldBe(expected);
    }

    [Test]
    [Arguments(0, 0, 1000)]
    [Arguments(250, 250, 750)]
    [Arguments(1200, 1999.2, 1)]
    [Arguments(1999.8, 2000.1, 0)]
    public void UntilNextSecond_CountsFromTheSecondThatIsShown(double shown, double now, int expected)
    {
        ClockTime.UntilNextSecond(TimeSpan.FromMilliseconds(shown), TimeSpan.FromMilliseconds(now)).ShouldBe(TimeSpan.FromMilliseconds(expected));
    }
}
