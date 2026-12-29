using System.Globalization;
using System.Text.RegularExpressions;
using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Web.Client.Drawing;
using Simulturn.Web.Client.Map;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.Test;

public sealed partial class EdgeDrawingTest
{
    private static readonly Hexagon _home = new(0, 0);
    private static readonly Hexagon _neighbor = new(1, 0);

    [Test]
    public void Of_LiesOnTheEdgeAndPointsWhereTheyGo()
    {
        foreach (Hexagon to in _home.Neighbors())
        {
            DrawnArrow arrow = Draw(_home, to);
            ScreenPoint[] corners = [.. Points(arrow.Shape, arrow.Middle)];
            ScreenPoint count = Moved(arrow.CountCenter, arrow.Middle);

            corners.MinBy(corner => corner.DistanceTo(Center(to))).ShouldBe(corners[3], "the point of the arrow");
            corners[3].DistanceTo(Center(to)).ShouldBeLessThan(corners[3].DistanceTo(Center(_home)));
            corners[0].DistanceTo(Center(_home)).ShouldBeLessThan(corners[0].DistanceTo(Center(to)));
            (count.DistanceTo(Center(_home)) + count.DistanceTo(Center(to))).ShouldBe(Center(_home).DistanceTo(Center(to)), 0.1, "the number is in the middle of the way");
        }
    }

    [Test]
    public void Of_TwoArmiesThatChangePlaces_LieSideBySide()
    {
        DrawnArrow there = Draw(_home, _neighbor, sharesEdge: true);
        DrawnArrow back = Draw(_neighbor, _home, sharesEdge: true);

        // To the right of whoever goes: below the middle on the way to the right, above it on the way back.
        there.Middle.Y.ShouldBeGreaterThan(Center(_home).Y);
        back.Middle.Y.ShouldBeLessThan(Center(_home).Y);
        Points(there.Shape, there.Middle).Take(3).Min(corner => corner.Y).ShouldBeGreaterThan(Center(_home).Y - 1);
        Points(back.Shape, back.Middle).Take(3).Max(corner => corner.Y).ShouldBeLessThan(Center(_home).Y + 1);
    }

    [Test]
    public void Of_AnArrowOfTheChosenField_IsTheSameDrawingFurtherOut()
    {
        foreach ((Hexagon from, Hexagon to) in new[] { (_home, _neighbor), (_neighbor, _home) })
        {
            DrawnArrow lying = Draw(from, to);
            DrawnArrow lifted = Draw(from, to, chosen: _home);

            lifted.Middle.X.ShouldBeGreaterThan(lying.Middle.X);
            // So it can glide there.
            (lifted with { Middle = lying.Middle }).ShouldBe(lying);
            Draw(from, to, chosen: new Hexagon(5, 5)).ShouldBe(lying);
        }
    }

    [Test]
    public void ArrowStrokes_AreOneFromTheEndOfTheArrowToItsPoint()
    {
        foreach (Hexagon to in _home.Neighbors())
        {
            DrawnArrow arrow = Draw(_home, to);
            ScreenPoint[] corners = [.. Points(arrow.Shape, arrow.Middle)];
            ScreenPoint[] line = [.. Points(EdgeDrawing.ArrowStrokes(new FieldWay(_home, to)).Paths.ShouldHaveSingleItem(), arrow.Middle)];

            line[1].DistanceTo(corners[3]).ShouldBe(0, 0.1, "the point");
            line[0].DistanceTo(corners[0]).ShouldBe(line[0].DistanceTo(corners[6]), 0.1, "the middle of the end");
        }
    }

    [Test]
    public void Tip_PointsAtTheNeighborWithItsKeyInside()
    {
        foreach (Hexagon neighbor in _home.Neighbors())
        {
            MapTip place = new(new FieldWay(_home, neighbor), 'K');
            DrawnTip tip = EdgeDrawing.Of(place, sharesEdge: false);
            ScreenPoint[] points = [.. Points(tip.Path, tip.Base)];

            tip.Base.DistanceTo(Center(_home)).ShouldBeGreaterThan(Center(_home).DistanceTo(Center(neighbor)) / 2 * FieldDrawing.Raised, "it stands outside of the lifted field");
            points.MinBy(point => point.DistanceTo(Center(neighbor))).ShouldBe(points[1]);
            Moved(tip.KeyCenter, tip.Base).DistanceTo(Center(_home)).ShouldBeInRange(points[0].DistanceTo(Center(_home)) * 0.9, points[1].DistanceTo(Center(_home)));
            EdgeDrawing.Of(place, sharesEdge: true).Base.DistanceTo(tip.Base).ShouldBeGreaterThan(1, "it makes room for an arrow");
        }
    }

    private static DrawnArrow Draw(Hexagon from, Hexagon to, Hexagon? chosen = null, bool sharesEdge = false)
    {
        return EdgeDrawing.Of(new FieldArrow(new FieldWay(from, to), 3, Pen.Own), chosen, sharesEdge);
    }

    private static ScreenPoint Center(Hexagon hexagon) => HexLayout.Center(hexagon, FieldDrawing.Size);

    private static ScreenPoint Moved(ScreenPoint point, ScreenPoint by) => new(point.X + by.X, point.Y + by.Y);

    // The points of a path that is drawn around a place of the map, where they lie on the map.
    private static IEnumerable<ScreenPoint> Points(string path, ScreenPoint around)
    {
        return Pairs().Matches(path).Select(match => Moved(new ScreenPoint(
            double.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture),
            double.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture)), around));
    }

    [GeneratedRegex(@"(-?[\d.]+) (-?[\d.]+)")]
    private static partial Regex Pairs();
}
