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
        sight.Age.ShouldBe(0);
    }

    [Test]
    public void Of_WhatWasSeenEarlier_CountsTheTurnsSince()
    {
        Sight sight = Sight.Of(new Known<int>(0, 3), 7);

        sight.Value.ShouldBe(new SeenBefore(3, Age: 4));
        sight.Age.ShouldBe(4);
    }

    [Test]
    public void Of_WhatWasNeverSeen_IsAsOldAsTheGame()
    {
        Sight.Of(new Known<int>(0, null), 7).Value.ShouldBe(new NeverSeen(7));
        Sight.Of(new Known<int>(0, null), 0).Age.ShouldBe(0);
    }
}
