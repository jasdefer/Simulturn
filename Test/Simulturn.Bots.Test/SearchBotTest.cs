using Simulturn.Bots.Catalog;
using Simulturn.Bots.Catalog.Search;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;
using Simulturn.Test.Common;
using System.Collections.Frozen;

namespace Simulturn.Bots.Test;

public sealed class SearchBotTest
{
    private const string Player = BotGame.Player;
    private const string Opponent = BotGame.Opponent;
    private static readonly Hexagon _start = new Hexagon(-1, 0);
    private static readonly Hexagon _center = new Hexagon(0, 0);
    private static readonly Hexagon _opponentStart = new Hexagon(1, 0);

    /// <summary>
    /// A bot that looks less far ahead than the one of the catalog: the behaviours of these tests
    /// do not need more, and the tests stay fast.
    /// </summary>
    private static SearchBot Bot()
    {
        return new SearchBot(new SearchBotOptions() { Playouts = 60, Horizon = 30 });
    }

    /// <summary>
    /// A map of 3 hexagons in a line. The bot starts on one end with 5 dots and a plane, an
    /// opponent on the other end, and the center is free or guarded.
    /// </summary>
    private static GameSettings CreateSettings(int startHexagonMatter, int centerMatter = 0, Army? centerGuard = null)
    {
        return TestSettings.Create(
            Maps.Line(-1, 1)
                .SetItem(_start, Maps.Start(Player, startHexagonMatter))
                .SetItem(_center, Maps.Hexagon(centerMatter).WithGuard(centerGuard ?? Army.Empty))
                .SetItem(_opponentStart, Maps.Start(Opponent, matter: 0)));
    }

    [Test]
    public void SpaceRunningOut_IsOrderedAnAxisInTime()
    {
        // The plane gives 10 space, the 5 dots take 5, and the plane trains one dot per turn while
        // harvesters are missing. Without an axis the space ends after 5 turns.
        GameSettings settings = CreateSettings(startHexagonMatter: 100000);

        var (states, commands) = BotGame.Play(settings, Bot(), turns: 12);

        commands.ShouldContain(x => x.Values.Any(command => command.Construction.Axis > 0));
        states[^1].PlayerStates[Player].Armies[_start].Dot.ShouldBeGreaterThan((short)10);
    }

    [Test]
    public void FreeHexagonWithMatter_IsClaimedWithAPlane()
    {
        GameSettings settings = CreateSettings(startHexagonMatter: 3000, centerMatter: 10000);

        var (states, _) = BotGame.Play(settings, Bot(), turns: 40);

        states.ShouldContain(x => x.PlayerStates[Player].Compounds.GetValueOrDefault(_center).Plane == 1);
    }

    [Test]
    public void GuardedHexagonWithMatter_IsClearedAndClaimed()
    {
        // The only hexagon to grow on is guarded: the bot has to train fighting units for it first.
        GameSettings settings = CreateSettings(startHexagonMatter: 3000, centerMatter: 10000, centerGuard: new Army() { Dot = 3 });

        var (states, _) = BotGame.Play(settings, Bot(), turns: 60);

        states.ShouldContain(x => x.NeutralArmies.GetValueOrDefault(_center).IsEmpty);
        states.ShouldContain(x => x.PlayerStates[Player].Compounds.GetValueOrDefault(_center).Plane == 1);
    }

    [Test]
    public void OpponentThatOrdersNothing_IsDefeated()
    {
        GameSettings settings = CreateSettings(startHexagonMatter: 5000);
        Dictionary<string, IBot> bots = new() { { Player, Bot() }, { Opponent, new IdleBot() } };

        MatchResult result = Match.Play(settings, bots, new MatchLimits() { MaxTurns = 150 });

        result.End.ShouldBe(MatchEnd.Victory);
        result.WinnerId.ShouldBe(Player);
    }

    [Test]
    public void OtherPricesDurationsAndRanges_StillDefeatAnOpponentThatOrdersNothing()
    {
        // No number of the settings is built into the bot: everything costs and lasts something
        // else here, the units move further, and the bot starts with an upgrade.
        GameSettings standard = CreateSettings(startHexagonMatter: 8000);
        GameSettings settings = standard with
        {
            ArmyCost = new Army() { Dot = 50, Triangle = 300, Circle = 120, Square = 250 },
            CompoundCost = new Compound() { Plane = 200, Axis = 250, Dome = 100, Pyramid = 300, Cube = 200 },
            TrainingDuration = new Army() { Dot = 2, Triangle = 1, Circle = 3, Square = 4 },
            ConstructionDuration = new Compound() { Plane = 2, Axis = 4, Dome = 1, Pyramid = 5, Cube = 2 },
            RequiredSpace = new Army() { Dot = 2, Triangle = 2, Circle = 4, Square = 1 },
            MovementRange = new Army() { Dot = 2, Triangle = 2, Circle = 1, Square = 2 },
            StartUpgrades = new Dictionary<string, ImmutableArray<Upgrade>>() { { Player, [Upgrade.StartMatter, Upgrade.AxisSpace] } }.ToFrozenDictionary()
        };
        Dictionary<string, IBot> bots = new() { { Player, Bot() }, { Opponent, new IdleBot() } };

        MatchResult result = Match.Play(settings, bots, new MatchLimits() { MaxTurns = 200 });

        result.End.ShouldBe(MatchEnd.Victory);
        result.WinnerId.ShouldBe(Player);
    }

    [Test]
    public void UpgradeOfTheFightingUnits_IsResearchedAgainstAnOpponentThatFights()
    {
        // The maps of the arena offer the upgrades of the fight exponent on every start hexagon.
        GameSettings settings = DefaultSettings.Create(MapGeneratorOptions.Expansions with { Seed = 2 });
        Dictionary<string, IBot> bots = new() { { Player, BotCatalog.Find("rules").Create(2) }, { Opponent, new SearchBot() } };
        List<GameState> states = [];

        Match.Play(settings, bots, new MatchLimits() { MaxTurns = 80 }, turn => states.Add(turn.State));

        states.ShouldContain(x => x.PlayerStates[Opponent].UpgradeLevels.Values.Any(level => level > 0));
    }

    [Test]
    public void SameSettings_PlayTheSameMatch()
    {
        // The bot rolls no dice: the seed of the catalog is not used.
        GameSettings settings = DefaultSettings.Create(MapGeneratorOptions.Expansions);
        MatchLimits limits = new() { MaxTurns = 60 };
        Dictionary<string, IBot> Bots() => new() { { Player, Bot() }, { Opponent, BotCatalog.Find("rules").Create(2) } };

        List<string> first = [];
        List<string> second = [];
        MatchResult firstResult = Match.Play(settings, Bots(), limits, turn => first.Add(GameStateSnapshot.Of(turn.State)));
        MatchResult secondResult = Match.Play(settings, Bots(), limits, turn => second.Add(GameStateSnapshot.Of(turn.State)));

        secondResult.ShouldBe(firstResult);
        second.ShouldBe(first);
    }

    [Test]
    public void MatchesAgainstEveryBot_IssueOnlyValidCommandsOnEveryMapType()
    {
        MatchLimits limits = new() { MaxTurns = 80 };

        foreach (MapType map in MapGeneratorOptions.Playable)
        {
            GameSettings settings = DefaultSettings.Create(map.Options with { Seed = 1 });
            foreach (BotEntry opponent in BotCatalog.All)
            {
                Dictionary<string, IBot> bots = new() { { Player, Bot() }, { Opponent, opponent.Name == "search" ? Bot() : opponent.Create(-1) } };

                // Invalid commands of a bot throw.
                Should.NotThrow(() => Match.Play(settings, bots, limits), $"map {map.Name}, against {opponent.Name}");
            }
        }
    }

    [Test]
    public void ThreePlayers_IssueOnlyValidCommands()
    {
        ImmutableArray<string> players = Maps.PlayerIds(3);
        GameSettings settings = TestSettings.Create(
            Maps.Disc(2, matter: 4000)
                .SetItem(new Hexagon(-2, 0), Maps.Start(players[0], 5000))
                .SetItem(new Hexagon(2, -2), Maps.Start(players[1], 5000))
                .SetItem(new Hexagon(0, 2), Maps.Start(players[2], 5000)));
        Dictionary<string, IBot> bots = new() { { players[0], Bot() }, { players[1], Bot() }, { players[2], BotCatalog.Find("rules").Create(3) } };

        Should.NotThrow(() => Match.Play(settings, bots, new MatchLimits() { MaxTurns = 120 }));
    }
}
