using Shouldly;
using Simulturn.Web.Client.GameTable;

namespace Simulturn.Web.Client.Test;

public sealed class LeafingTest
{
    [Test]
    [Arguments(5, 1, 6)]
    [Arguments(5, -1, 4)]
    [Arguments(0, -1, 0)]
    [Arguments(9, 1, 9)]
    public void Step_StaysBetweenTheStartAndTheLastTurn(int turn, int sheets, int expected)
    {
        Leafing.Step(turn, sheets, lastTurn: 9).ShouldBe(expected);
    }

    [Test]
    [Arguments("ArrowLeft", 4)]
    [Arguments("ArrowRight", 6)]
    [Arguments("Home", 0)]
    [Arguments("End", 9)]
    [Arguments("a", 5)]
    public void AfterKey_LeafsByTheKey(string key, int expected)
    {
        Leafing.AfterKey(5, key, lastTurn: 9).ShouldBe(expected);
    }

    [Test]
    public void Labels_NameTheSheetsBesideTheTurn()
    {
        Leafing.BackLabel(5).ShouldBe("Turn 4");
        Leafing.ForwardLabel(5, lastTurn: 9).ShouldBe("Turn 6");
    }

    [Test]
    public void Labels_NoSheetBeyondTheStartAndTheLastTurn()
    {
        Leafing.BackLabel(0).ShouldBeNull();
        Leafing.ForwardLabel(9, lastTurn: 9).ShouldBeNull();
        Leafing.ForwardLabel(0, lastTurn: 0).ShouldBeNull();
    }
}
