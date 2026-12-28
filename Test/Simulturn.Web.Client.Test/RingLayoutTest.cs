using System.Collections.Immutable;
using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Web.Client.Drawing;
using Simulturn.Web.Client.Map;

namespace Simulturn.Web.Client.Test;

public sealed class RingLayoutTest
{
    [Test]
    public void Of_SeveralParts_FillTheCircleFromTheTopWithoutAGap()
    {
        ImmutableArray<RingSpan> spans = RingLayout.Of([Part(Unit.Triangle, 5), Part(Unit.Circle, 4), Part(Unit.Dot, 2)]);

        spans[0].From.ShouldBe(-90);
        spans[1].From.ShouldBe(spans[0].To);
        spans[2].From.ShouldBe(spans[1].To);
        spans[2].To.ShouldBe(270, tolerance: 0.001);
    }

    [Test]
    public void Of_PartsOfTheSameSize_AreEquallyLong()
    {
        ImmutableArray<RingSpan> spans = RingLayout.Of([Part(Unit.Triangle, 3), Part(Unit.Square, 3)]);

        (spans[0].To - spans[0].From).ShouldBe(180, tolerance: 0.001);
    }

    [Test]
    public void Of_OnePart_HasItsSignAtTheTop()
    {
        RingSpan span = RingLayout.Of([Part(Unit.Dot, 7)]).Single();

        (span.To - span.From).ShouldBe(360, tolerance: 0.001);
        span.Middle.ShouldBe(-90, tolerance: 0.001);
    }

    [Test]
    public void Of_EveryTypeThereAndInTraining_LeavesEachItsLeastLength()
    {
        ImmutableArray<RingPart> parts =
        [
            .. Enum.GetValues<Unit>().Select(unit => Part(unit, unit == Unit.Triangle ? 500 : 1)),
            .. Enum.GetValues<Unit>().Select(unit => new RingPart(unit, 1, LineKind.Dashed))
        ];

        RingLayout.Of(parts).ShouldAllBe(span => span.To - span.From >= RingLayout.LeastDegrees);
    }

    [Test]
    public void Of_NoPart_IsEmpty()
    {
        RingLayout.Of([]).ShouldBeEmpty();
    }

    private static RingPart Part(Unit unit, int count) => new(unit, count, LineKind.Solid);
}
