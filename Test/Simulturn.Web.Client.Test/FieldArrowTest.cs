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
    public void Of_LeadsFromTheOneFieldIntoTheOther()
    {
        foreach (Hexagon to in _home.Neighbors())
        {
            ScreenPoint[] points = [.. Points(FieldDrawing.Of(new FieldArrow(_home, to, 3, Pen.Own), lifted: false).Path)];

            points[0].DistanceTo(Center(_home)).ShouldBeLessThan(points[0].DistanceTo(Center(to)));
            points.ShouldContain(point => point.DistanceTo(Center(to)) < point.DistanceTo(Center(_home)));
        }
    }

    [Test]
    public void Of_TwoArmiesThatChangePlaces_LieOnBothSidesOfTheMiddle()
    {
        DrawnArrow there = FieldDrawing.Of(new FieldArrow(_home, _neighbor, 3, Pen.Own), lifted: false);
        DrawnArrow back = FieldDrawing.Of(new FieldArrow(_neighbor, _home, 4, Pen.Own), lifted: false);

        // To the right of whoever goes: below the middle on the way to the right, above it on the way back.
        Points(there.Path).First().Y.ShouldBeGreaterThan(Center(_home).Y);
        Points(back.Path).First().Y.ShouldBeLessThan(Center(_home).Y);
        there.LabelCenter.DistanceTo(back.LabelCenter).ShouldBeGreaterThan(there.LabelRadius + back.LabelRadius);
        (there.Label, back.Label).ShouldBe(("3", "4"));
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
