using Simulturn.Core.Rules.Model;
using Simulturn.Core.Setup;
using Simulturn.Lab.Arena;

namespace Simulturn.Lab.Test;

public sealed class NearMapsTest
{
    [Test]
    [Arguments(MapType.HomeOnly)]
    [Arguments(MapType.Expansions)]
    [Arguments(MapType.Guarded)]
    public void Map_IsThePresetWithItsMatterMovedALittle(MapType type)
    {
        foreach (int seed in Enumerable.Range(1, 50))
        {
            GameSettings preset = DefaultSettings.Create(MapGeneratorOptions.Of(type) with { Seed = seed });

            GameSettings near = NearMaps.Create(type, seed);

            near.Seed.ShouldBe(seed);
            near.StartMatter.ShouldBeInRange(475, 525);
            near.Hexagons.ShouldBe(preset.Hexagons);
            foreach (Hexagon hexagon in preset.Hexagons)
            {
                HexagonSettings expected = preset.HexagonSettings[hexagon];
                HexagonSettings actual = near.HexagonSettings[hexagon];
                ((double)actual.Matter).ShouldBe(expected.Matter, 0.05 * expected.Matter);
                (actual with { Matter = expected.Matter }).ShouldBe(expected);
            }
        }
    }

    [Test]
    [Arguments(MapType.HomeOnly)]
    [Arguments(MapType.Expansions)]
    [Arguments(MapType.Guarded)]
    public void EverySeed_GivesAnotherMapAndTheSameOneAgain(MapType type)
    {
        List<string> maps = [.. Enumerable.Range(1, 200).Select(seed => Describe(NearMaps.Create(type, seed)))];
        List<string> again = [.. Enumerable.Range(1, 200).Select(seed => Describe(NearMaps.Create(type, seed)))];

        maps.Distinct().Count().ShouldBeGreaterThan(195);
        again.ShouldBe(maps);
    }

    private static string Describe(GameSettings settings)
    {
        return string.Join(";", settings.Hexagons.Select(x => $"{x} {settings.HexagonSettings[x].Matter}").Append($"{settings.StartMatter}"));
    }
}
