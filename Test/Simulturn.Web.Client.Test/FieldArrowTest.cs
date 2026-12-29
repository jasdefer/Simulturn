using System.Globalization;
using System.Text.RegularExpressions;
using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;
using Simulturn.Test.Common;
using Simulturn.Web.Client.Drawing;
using Simulturn.Web.Client.Map;
using Simulturn.Web.Client.Sheets;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.Test;

public sealed partial class FieldArrowTest
{
    private const string First = "Player01";
    private const string Second = "Player02";

    private static readonly Hexagon _home = new(0, 0);
    private static readonly Hexagon _neighbor = new(1, 0);
    private static readonly GameState _state = new(DefaultSettings.Create(Maps.Line(0, 2)
        .SetItem(_home, Maps.Start(First))
        .SetItem(new Hexagon(2, 0), Maps.Start(Second))));

    [Test]
    public void All_IsOneArrowPerDestinationInThePenOfWhoGoes()
    {
        PlayerSheet sheet = TestSheets.Last(First, _state) with
        {
            Commands = new CommandsBuilder().Move(_home, _neighbor, new Army() { Dot = 2 }).ToImmutable()
        };

        FieldArrow.All(KnownField.All(sheet), PlayerLabels.SeenBy(_state.GameSettings, First))
            .ShouldBe([new FieldArrow(_home, _neighbor, 2, Pen.Own)]);
    }

    [Test]
    public void All_WithoutOrders_IsNoArrow()
    {
        FieldArrow.All(KnownField.All(_state), PlayerLabels.Watching(_state.GameSettings)).ShouldBeEmpty();
    }

    [Test]
    public void Of_LiesOnTheEdgeAndPointsWhereTheyGo()
    {
        foreach (Hexagon to in _home.Neighbors())
        {
            DrawnArrow arrow = Draw(_home, to);
            ScreenPoint[] corners = [.. Points(arrow.Shape)];

            corners.MinBy(corner => corner.DistanceTo(Center(to))).ShouldBe(corners[3], "the point of the arrow");
            corners[3].DistanceTo(Center(to)).ShouldBeLessThan(corners[3].DistanceTo(Center(_home)));
            corners[0].DistanceTo(Center(_home)).ShouldBeLessThan(corners[0].DistanceTo(Center(to)));
            (arrow.CountCenter.DistanceTo(Center(_home)) + arrow.CountCenter.DistanceTo(Center(to))).ShouldBe(Center(_home).DistanceTo(Center(to)), 0.1, "the number is in the middle of the way");
        }
    }

    [Test]
    public void Of_TwoArmiesThatChangePlaces_LieSideBySide()
    {
        DrawnArrow there = Draw(_home, _neighbor, sharesEdge: true);
        DrawnArrow back = Draw(_neighbor, _home, sharesEdge: true);

        // To the right of whoever goes: below the middle on the way to the right, above it on the way back.
        there.CountCenter.Y.ShouldBeGreaterThan(Center(_home).Y);
        back.CountCenter.Y.ShouldBeLessThan(Center(_home).Y);
        Points(there.Shape).Take(3).Min(corner => corner.Y).ShouldBeGreaterThan(Center(_home).Y - 1);
        Points(back.Shape).Take(3).Max(corner => corner.Y).ShouldBeLessThan(Center(_home).Y + 1);
    }

    [Test]
    public void Of_AnArrowOfTheChosenField_LiesFurtherOutOnBothWays()
    {
        double lifted = Draw(_home, _neighbor, chosen: _home).CountCenter.X;

        lifted.ShouldBeGreaterThan(Draw(_home, _neighbor).CountCenter.X);
        Draw(_neighbor, _home, chosen: _home).CountCenter.X.ShouldBeGreaterThan(Draw(_neighbor, _home).CountCenter.X);
        Draw(_home, _neighbor, chosen: new Hexagon(5, 5)).CountCenter.X.ShouldBe(Draw(_home, _neighbor).CountCenter.X);
    }

    [Test]
    public void SharesEdge_OnlyWithWhatLeadsTheOtherWay()
    {
        FieldArrow arrow = new(_neighbor, _home, 3, Pen.Own);
        FieldArrow back = new(_home, _neighbor, 1, Pen.Own);
        FieldArrow other = new(_home, new Hexagon(0, 1), 1, Pen.Own);
        MapTip tip = new(_neighbor, 'K');

        arrow.SharesEdge([arrow, other], null, []).ShouldBeFalse();
        arrow.SharesEdge([arrow, back], null, []).ShouldBeTrue();
        arrow.SharesEdge([arrow], _home, [tip]).ShouldBeTrue();
        tip.SharesEdge([arrow], _home).ShouldBeTrue();
        tip.SharesEdge([back, other], _home).ShouldBeFalse();
    }

    [Test]
    public void Tip_PointsAtTheNeighborWithItsKeyInside()
    {
        foreach (Hexagon neighbor in _home.Neighbors())
        {
            DrawnTip tip = FieldDrawing.Tip(_home, neighbor);
            ScreenPoint[] points = [.. Points(tip.Path)];

            points.MinBy(point => point.DistanceTo(Center(neighbor))).ShouldBe(points[1]);
            tip.KeyCenter.DistanceTo(Center(_home)).ShouldBeInRange(points[0].DistanceTo(Center(_home)) * 0.9, points[1].DistanceTo(Center(_home)));
            FieldDrawing.Tip(_home, neighbor, sharesEdge: true).KeyCenter.DistanceTo(tip.KeyCenter).ShouldBeGreaterThan(1, "it makes room for an arrow");
        }
    }

    [Test]
    public void Grips_AreOnePerTypeAndNoneForWhatIsStillInTraining()
    {
        FieldChannels chosen = new(_home)
        {
            Ring = new FieldRing(Pen.Own,
            [
                new RingPart(Unit.Dot, 3, LineKind.Solid),
                new RingPart(Unit.Square, 2, LineKind.Solid, Leaving: true),
                new RingPart(Unit.Circle, 1, LineKind.Dashed)
            ])
        };

        FieldDrawing.Grips(chosen).Select(grip => grip.Unit).ShouldBe([Unit.Dot, Unit.Square]);
        FieldDrawing.Grips(new FieldChannels(_home)).ShouldBeEmpty();
    }

    private static DrawnArrow Draw(Hexagon from, Hexagon to, Hexagon? chosen = null, bool sharesEdge = false)
    {
        return FieldDrawing.Of(new FieldArrow(from, to, 3, Pen.Own), chosen, sharesEdge);
    }

    private static ScreenPoint Center(Hexagon hexagon) => HexLayout.Center(hexagon, FieldDrawing.Size);

    private static IEnumerable<ScreenPoint> Points(string path)
    {
        return Pairs().Matches(path).Select(match => new ScreenPoint(
            double.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture),
            double.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture)));
    }

    [GeneratedRegex(@"(-?[\d.]+) (-?[\d.]+)")]
    private static partial Regex Pairs();
}
