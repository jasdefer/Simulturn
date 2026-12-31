using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Web.Client.Map;
using Simulturn.Web.Client.Sheets;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.Test;

public sealed class MapViewTest
{
    [Test]
    public void OfKey_TheKeyOfAView_GivesTheView()
    {
        foreach (MapView view in Enum.GetValues<MapView>())
        {
            MapViews.OfKey(view.Key).ShouldBe(view);
        }
    }

    [Test]
    [Arguments("9")]
    [Arguments("ArrowLeft")]
    public void OfKey_AnyOtherKey_ChangesNothing(string key)
    {
        MapViews.OfKey(key).ShouldBeNull();
    }

    [Test]
    public void Fields_OfEveryView_TellHowMuchOfAFieldIsSeen()
    {
        KnownField inSight = new(new Hexagon(1, 0), [], Matter: 0, StartMatter: 0, new InSight(), new InSight(), new SeatedPlayer("Player01"));
        KnownField[] fields =
        [
            inSight,
            inSight with { UnitsSeen = new SeenBefore(1) },
            inSight with { UnitsSeen = new SeenBefore(1), Seen = new SeenBefore(1) },
            inSight with { UnitsSeen = new NeverSeen(), Seen = new NeverSeen() }
        ];

        foreach (MapView view in Enum.GetValues<MapView>())
        {
            view.Fields(fields, new Dictionary<string, PlayerLabel>()).Select(field => field.SightLevel)
                .ShouldBe([SightLevel.Full, SightLevel.Half, SightLevel.Before, SightLevel.Never], $"the view {view}");
        }
    }
}
