using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;
using Simulturn.Web.Client.Sheets;

namespace Simulturn.Web.Client.Test;

public sealed class PlayerSheetTest
{
    private const string Player = "Player01";

    private static readonly GameState _start = new(DefaultSettings.Create(MapGeneratorOptions.Guarded));

    [Test]
    public void After_CarriesWhatWasSeenOnEarlierSheets()
    {
        Hexagon home = _start.PlayerStates[Player].Armies.Keys.First();
        GameState gone = _start with
        {
            Turn = 1,
            PlayerStates = _start.PlayerStates.SetItem(Player, _start.PlayerStates[Player] with { Armies = _start.PlayerStates[Player].Armies.Clear() })
        };

        PlayerSheet sheet = TestSheets.Last(Player, _start, gone);

        sheet.Knowledge.LastSeen(home).ShouldBe((ushort)0);
        sheet.View.Observations[home].RemainingMatter.ShouldBeNull();
    }

    [Test]
    public void Age_CountsTheTurnsSinceTheSighting()
    {
        PlayerSheet sheet = TestSheets.Last(Player, _start with { Turn = 7 });

        sheet.Age(7).ShouldBe(0);
        sheet.Age(3).ShouldBe(4);
    }

    [Test]
    public void Age_OfWhatWasNeverSeen_CountsFromTheStart()
    {
        TestSheets.Last(Player, _start with { Turn = 7 }).Age(null).ShouldBe(7);
        TestSheets.Last(Player, _start).Age(null).ShouldBe(0);
    }
}
