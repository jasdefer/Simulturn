using System.Collections.Immutable;
using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Web.Client.GameTable;
using Simulturn.Web.Client.Map;
using Simulturn.Web.Client.Sheets;
using Simulturn.Web.Client.Signs;
using static Simulturn.Web.Client.Test.TestGames;

namespace Simulturn.Web.Client.Test;

public sealed class WhereItWasTest
{
    [Test]
    public void Fields_ShowWhoHeldThemAndNothingElse()
    {
        ImmutableArray<FieldChannels> fields = Fields(FarApart);

        fields.Length.ShouldBe(FarApart.Hexagons.Length);
        fields.ShouldContain(new FieldChannels(Home) { Area = Pen.Own });
        fields.ShouldContain(new FieldChannels(new Hexagon(5, 0)));
    }

    [Test]
    public void Fields_WithBuildingsAlone_AreHeldToo()
    {
        PlayerState you = FarApart.PlayerStates[You];

        Fields(FarApart with { PlayerStates = FarApart.PlayerStates.SetItem(You, you with { Armies = you.Armies.Clear() }) })
            .ShouldContain(new FieldChannels(Home) { Area = Pen.Own });
    }

    private static ImmutableArray<FieldChannels> Fields(GameState state)
    {
        PlayerSheet sheet = TestSheets.Last(You, state);
        return WhereItWas.Fields(sheet, PlayerLabels.SeenBy(state.GameSettings, You));
    }
}
