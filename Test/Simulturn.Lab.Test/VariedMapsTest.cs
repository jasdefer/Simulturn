using Simulturn.Core.Rules.Model;
using Simulturn.Core.Setup;
using Simulturn.Lab.Arena;

namespace Simulturn.Lab.Test;

public sealed class VariedMapsTest
{
    /// <summary>
    /// What makes a map another one: the matter and the guards of its hexagons, and what the players start with.
    /// </summary>
    private static string Describe(GameSettings settings)
    {
        return string.Join(";", settings.Hexagons.Select(x => $"{x} {settings.HexagonSettings[x].Matter} {settings.HexagonSettings[x].NeutralArmy} {settings.HexagonSettings[x].PlayerInitialization?.InitialArmy}")
            .Append(settings.StartMatter.ToString(System.Globalization.CultureInfo.InvariantCulture)));
    }

    [Test]
    [Arguments(MapType.HomeOnly)]
    [Arguments(MapType.Expansions)]
    [Arguments(MapType.Guarded)]
    public void EverySeed_GivesAnotherMapAndTheSameOneAgain(MapType type)
    {
        List<string> maps = [.. Enumerable.Range(1, 200).Select(seed => Describe(VariedMaps.Create(type, seed)))];
        List<string> again = [.. Enumerable.Range(1, 200).Select(seed => Describe(VariedMaps.Create(type, seed)))];

        maps.Distinct().Count().ShouldBeGreaterThan(195);
        again.ShouldBe(maps);
    }

    [Test]
    [Arguments(MapType.HomeOnly, false, false)]
    [Arguments(MapType.Expansions, true, false)]
    [Arguments(MapType.Guarded, true, true)]
    public void Map_KeepsWhatMakesItsType(MapType type, bool hasFreeFields, bool hasGuards)
    {
        foreach (int seed in Enumerable.Range(1, 50))
        {
            GameSettings settings = VariedMaps.Create(type, seed);

            settings.Seed.ShouldBe(seed);
            settings.PlayerIds.Length.ShouldBe(2);
            settings.HexagonSettings.Values.Any(x => x.PlayerInitialization is null && x.Matter > 0).ShouldBe(hasFreeFields);
            settings.HexagonSettings.Values.Any(x => !x.NeutralArmy.IsEmpty).ShouldBe(hasGuards);
        }
    }
}
