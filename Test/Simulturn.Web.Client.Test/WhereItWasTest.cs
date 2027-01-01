using System.Collections.Immutable;
using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;
using Simulturn.Web.Client.GameTable;
using Simulturn.Web.Client.Map;
using Simulturn.Web.Client.Sheets;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.Test;

public sealed class WhereItWasTest
{
    private const string You = "Player01";

    private static readonly Hexagon _home = new(0, 0);

    private static readonly GameState _start = new(DefaultSettings.Create(Maps.Line(0, 10, matter: 1000)
        .SetItem(_home, Maps.Start(You))
        .SetItem(new Hexagon(10, 0), Maps.Start("Player02"))));

    [Test]
    public void Fields_ShowWhoHeldThemAndNothingElse()
    {
        ImmutableArray<FieldChannels> fields = Fields(_start);

        fields.Length.ShouldBe(_start.Hexagons.Length);
        fields.ShouldContain(new FieldChannels(_home) { Area = Pen.Own });
        fields.ShouldContain(new FieldChannels(new Hexagon(5, 0)));
    }

    [Test]
    public void Fields_WithBuildingsAlone_AreHeldToo()
    {
        PlayerState you = _start.PlayerStates[You];

        Fields(_start with { PlayerStates = _start.PlayerStates.SetItem(You, you with { Armies = you.Armies.Clear() }) })
            .ShouldContain(new FieldChannels(_home) { Area = Pen.Own });
    }

    private static ImmutableArray<FieldChannels> Fields(GameState state)
    {
        PlayerSheet sheet = TestSheets.Last(You, state);
        return WhereItWas.Fields(sheet, PlayerLabels.SeenBy(state.GameSettings, You));
    }
}
