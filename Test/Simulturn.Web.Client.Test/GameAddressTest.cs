using Shouldly;
using Simulturn.Core.Setup;
using Simulturn.Web.Client.GameTable;

namespace Simulturn.Web.Client.Test;

public sealed class GameAddressTest
{
    [Test]
    public void Of_NothingGiven_IsTheDefault()
    {
        GameAddress address = GameAddress.Of(null, null, null);

        address.Map.ShouldBe(MapGeneratorOptions.Guarded);
        address.BotNames.ShouldBe(["rules", "random"]);
    }

    [Test]
    public void Of_MapSeedAndBots_TakesAllThree()
    {
        GameAddress address = GameAddress.Of("expansions", "7", "idle, rules-scout");

        address.Map.ShouldBe(MapGeneratorOptions.Expansions with { Seed = 7 });
        address.BotNames.ShouldBe(["idle", "rules-scout"]);
        address.TakeOverTurn.ShouldBeNull();
    }

    [Test]
    [Arguments("45", 45)]
    [Arguments("0", 0)]
    [Arguments("-1", null)]
    [Arguments("last", null)]
    [Arguments("", null)]
    public void Of_ATurn_IsTheOneToTakeOverAt(string turn, int? expected)
    {
        GameAddress.Of(null, null, null, turn).TakeOverTurn.ShouldBe(expected);
    }

    [Test]
    [Arguments("Nowhere", "x", "rules,nobody")]
    [Arguments("", "", "rules")]
    [Arguments("1", "", "rules")]
    [Arguments("Open", "1.5", "rules,random,idle")]
    public void Of_UnknownValues_KeepsTheDefault(string mapName, string seed, string botNames)
    {
        GameAddress address = GameAddress.Of(mapName, seed, botNames);

        address.Map.ShouldBe(MapGeneratorOptions.Guarded);
        address.BotNames.ShouldBe(["rules", "random"]);
    }

    [Test]
    public void Of_OnlyTheSeed_KeepsTheMapAndTheBots()
    {
        GameAddress address = GameAddress.Of(null, "3", null);

        address.Map.ShouldBe(MapGeneratorOptions.Guarded with { Seed = 3 });
        address.BotNames.ShouldBe(["rules", "random"]);
    }
}
