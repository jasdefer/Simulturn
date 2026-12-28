using Shouldly;
using Simulturn.Web.Client.GameTable;

namespace Simulturn.Web.Client.Test;

public sealed class TurnLineTest
{
    [Test]
    public void Path_GoesFromTheStartAtTheLeftEdgeToTheLastValueAtTheRightOne()
    {
        TurnLine.Path([1000, 1000, 500], top: 1000, width: 400, height: 100).ShouldBe("M0 0L200 0L400 50");
        TurnLine.Path([1000, 1000, 500, 0, 0], top: 1000, width: 400, height: 100).ShouldBe("M0 0L100 0L200 50L300 100L400 100");
    }

    [Test]
    public void Path_OfNothingButZeros_LiesOnTheGround()
    {
        TurnLine.Path([0], top: 0, width: 400, height: 100).ShouldBe("M0 100");
    }
}
