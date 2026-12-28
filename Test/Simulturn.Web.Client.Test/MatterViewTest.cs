using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Web.Client.Drawing;
using Simulturn.Web.Client.Map;
using Simulturn.Web.Client.Sheets;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.Test;

public sealed class MatterViewTest
{
    private const string You = "Player01";
    private const string Opponent = "Player02";

    private static readonly Hexagon _hexagon = new(1, 0);

    private static readonly Dictionary<string, PlayerLabel> _players = new()
    {
        [You] = new PlayerLabel("Player 1", Pen.Own),
        [Opponent] = new PlayerLabel("Player 2", Pen.Second)
    };

    [Test]
    public void Of_AFieldWithUnits_ShowsItsMatterAndNothingOfTheUnits()
    {
        FieldChannels field = ViewOf(Field(matter: 8000, new FieldOwner(You) { Units = new Army() { Dot = 3 } }));

        field.Center.ShouldBe(new FieldNumber("8k", Pen.Ink));
        field.Bar.ShouldBe(new FieldBar(Marker.Matter, 1));
        field.Area.ShouldBeNull();
        field.Ring.ShouldBeNull();
        field.Foot.ShouldBeNull();
    }

    [Test]
    public void Of_AHarvestedField_FillsItsBarWithTheShareThatIsLeft()
    {
        FieldChannels field = ViewOf(Field(matter: 2000));

        field.Center.ShouldBe(new FieldNumber("2k", Pen.Ink));
        field.Bar.ShouldBe(new FieldBar(Marker.Matter, 0.25));
    }

    [Test]
    public void Of_AFieldThatIsUsedUp_ShowsZeroInAnEmptyBar()
    {
        FieldChannels field = ViewOf(Field(matter: 0));

        field.Center.ShouldBe(new FieldNumber("0", Pen.Ink));
        field.Bar.ShouldBe(new FieldBar(Marker.Matter, 0));
    }

    [Test]
    public void Of_AFieldThatNeverHadMatter_StaysEmpty()
    {
        ViewOf(Field(matter: 0) with { StartMatter = 0 }).ShouldBe(new FieldChannels(_hexagon));
    }

    [Test]
    public void Of_AFieldWithBuildings_HasTheirBorder()
    {
        ViewOf(Field(matter: 8000, new FieldOwner(Opponent) { Buildings = new Compound() { Plane = 1 } }))
            .Border.ShouldBe(new FieldBorder(Pen.Second, LineKind.Solid));
    }

    [Test]
    public void Of_MatterOutOfSight_TellsHowOldItIs()
    {
        FieldChannels field = ViewOf(Field(matter: 6000) with { Seen = new SeenBefore(1, Age: 3) });

        field.Center.ShouldNotBeNull().Text.ShouldBe("6k");
        field.Age.ShouldBe(3);
    }

    [Test]
    public void Of_AFieldWithoutMatterAndYourBuildingsAlone_HasNoAge()
    {
        KnownField yours = Field(matter: 0, new FieldOwner(You) { Buildings = new Compound() { Plane = 1 } }) with { StartMatter = 0, Seen = new SeenBefore(1, Age: 3) };

        ViewOf(yours).Age.ShouldBeNull();
        ViewOf(yours with { Viewer = new SeatedPlayer(Opponent) }).Age.ShouldBe(3);
    }

    private static KnownField Field(int matter, params FieldOwner[] owners)
    {
        return new KnownField(_hexagon, [.. owners], matter, StartMatter: 8000, new InSight(), new InSight(), new SeatedPlayer(You));
    }

    private static FieldChannels ViewOf(KnownField field) => MatterView.Of(field, _players, FieldOrders.None);
}
