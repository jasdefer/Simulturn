using Shouldly;
using Simulturn.Core.Assessment;
using Simulturn.Web.Client.Sheets;

namespace Simulturn.Web.Client.Test;

public sealed class SightTest
{
    [Test]
    public void Of_WhatWasSeenThisTurn_IsInSight()
    {
        Sight sight = Sight.Of(new Known<int>(0, 7), 7);

        sight.Value.ShouldBe(new InSight());
    }

    [Test]
    public void Of_WhatWasSeenEarlier_TellsTheTurn()
    {
        Sight sight = Sight.Of(new Known<int>(0, 3), 7);

        sight.Value.ShouldBe(new SeenBefore(3));
    }

    [Test]
    public void Of_WhatWasNeverSeen_IsNeverSeenFromTheStartOn()
    {
        Sight.Of(new Known<int>(0, null), 7).Value.ShouldBe(new NeverSeen());
        Sight.Of(new Known<int>(0, null), 0).Value.ShouldBe(new NeverSeen());
    }
}
