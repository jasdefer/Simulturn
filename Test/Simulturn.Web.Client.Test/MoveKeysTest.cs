using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Web.Client.Map;

namespace Simulturn.Web.Client.Test;

public sealed class MoveKeysTest
{
    [Test]
    public void OfKey_LeadsWhereTheKeyLiesOnTheKeyboard()
    {
        // U I above, H K beside, N M below.
        Direction("KeyU").ShouldBe("upper left");
        Direction("KeyI").ShouldBe("upper right");
        Direction("KeyH").ShouldBe("left");
        Direction("KeyK").ShouldBe("right");
        Direction("KeyN").ShouldBe("lower left");
        Direction("KeyM").ShouldBe("lower right");
    }

    [Test]
    public void Around_GivesTheNeighborsOfTheKeys()
    {
        Hexagon hexagon = new(1, 2);

        MoveKeys.Around(hexagon).Select(place => place.Neighbor).ShouldBe(hexagon.Neighbors(), ignoreOrder: true);
        MoveKeys.Around(hexagon).ShouldAllBe(place => hexagon + MoveKeys.OfKey($"Key{place.Key}") == place.Neighbor);
    }

    private static string Direction(string code)
    {
        return HexLayout.DirectionName(Hexagon.Origin, Hexagon.Origin + MoveKeys.OfKey(code).ShouldNotBeNull());
    }
}
