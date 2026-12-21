using Shouldly;
using Simulturn.Web.Client.Map;

namespace Simulturn.Web.Client.Test;

public sealed class FieldNumberTest
{
    [Test]
    [Arguments(1, "1")]
    [Arguments(999, "999")]
    [Arguments(1000, "1k")]
    [Arguments(1099, "1k")]
    [Arguments(7350, "7.3k")]
    [Arguments(9999, "9.9k")]
    [Arguments(10000, "10k")]
    [Arguments(12999, "12k")]
    public void MatterText_IsShortAndNeverShowsMoreThanThereIs(int matter, string expected)
    {
        FieldNumber.MatterText(matter).ShouldBe(expected);
    }
}
