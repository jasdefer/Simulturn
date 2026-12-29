using Shouldly;
using Simulturn.Web.Client.Map;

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
}
