using Shouldly;
using Simulturn.Core.Setup;
using Simulturn.Web.Client.Sample;

namespace Simulturn.Web.Client.Test;

public sealed class SampleGameChoiceTest
{
    [Test]
    public void Of_NothingGiven_IsTheDefault()
    {
        SampleGameChoice choice = SampleGameChoice.Of(null, null, null);

        choice.Map.ShouldBe(MapGeneratorOptions.Guarded);
        choice.BotNames.ShouldBe(["rules", "random"]);
    }

    [Test]
    public void Of_MapSeedAndBots_TakesAllThree()
    {
        SampleGameChoice choice = SampleGameChoice.Of("expansions", "7", "idle, rules-scout");

        choice.Map.ShouldBe(MapGeneratorOptions.Expansions with { Seed = 7 });
        choice.BotNames.ShouldBe(["idle", "rules-scout"]);
        choice.OpenTurn.ShouldBeNull();
    }

    [Test]
    [Arguments("45", 45)]
    [Arguments("0", 0)]
    [Arguments("-1", null)]
    [Arguments("last", null)]
    [Arguments("", null)]
    public void Of_ATurn_IsOpen(string turn, int? expected)
    {
        SampleGameChoice.Of(null, null, null, turn).OpenTurn.ShouldBe(expected);
    }

    [Test]
    [Arguments("Nowhere", "x", "rules,nobody")]
    [Arguments("", "", "rules")]
    [Arguments("1", "", "rules")]
    [Arguments("Open", "1.5", "rules,random,idle")]
    public void Of_UnknownValues_KeepsTheDefault(string mapName, string seed, string botNames)
    {
        SampleGameChoice choice = SampleGameChoice.Of(mapName, seed, botNames);

        choice.Map.ShouldBe(MapGeneratorOptions.Guarded);
        choice.BotNames.ShouldBe(["rules", "random"]);
    }

    [Test]
    public void Of_OnlyTheSeed_KeepsTheMapAndTheBots()
    {
        SampleGameChoice choice = SampleGameChoice.Of(null, "3", null);

        choice.Map.ShouldBe(MapGeneratorOptions.Guarded with { Seed = 3 });
        choice.BotNames.ShouldBe(["rules", "random"]);
    }
}
