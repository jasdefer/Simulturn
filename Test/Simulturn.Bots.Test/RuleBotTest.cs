using Simulturn.Bots.Catalog;
using Simulturn.Bots.Catalog.Rules;
using Simulturn.Core.Engine;
using Simulturn.Core.Model;
using Simulturn.Core.Model.Commands;
using Simulturn.Core.Model.Report;
using Simulturn.Core.Model.State;
using Simulturn.Core.Setup;
using Simulturn.Test.Common;

namespace Simulturn.Bots.Test;

public sealed class RuleBotTest
{
    private const string Player = "Player01";
    private const string Opponent = "Player02";
    private static readonly Hexagon _start = new Hexagon(-1, 0);
    private static readonly Hexagon _center = new Hexagon(0, 0);
    private static readonly Hexagon _opponentStart = new Hexagon(1, 0);

    /// <summary>
    /// A map of 3 hexagons in a line. The bot starts on one end with 5 dots and a plane, an
    /// opponent that never orders anything on the other end, and the center is free or guarded.
    /// </summary>
    private static GameSettings CreateSettings(int startHexagonMatter, int centerMatter = 0, int startMatter = TestSettings.DefaultStartMatter, Army? army = null, Army? opponentArmy = null, Army? centerGuard = null, Compound? opponentCompound = null)
    {
        return TestSettings.Create(
            Maps.Line(-1, 1)
                .SetItem(_start, Maps.Start(Player, startHexagonMatter, army))
                .SetItem(_center, Maps.Hexagon(centerMatter) with { NeutralArmy = centerGuard ?? Army.Empty })
                .SetItem(_opponentStart, Maps.Start(Opponent, matter: 0, army: opponentArmy, compound: opponentCompound)),
            startMatter);
    }

    /// <summary>
    /// Plays the bot against an opponent that never gives an order and returns the states before
    /// every turn and the commands of the bot turn by turn.
    /// </summary>
    private static (List<GameState> States, List<IReadOnlyDictionary<Hexagon, Command>> Commands) Play(GameSettings settings, RuleBot bot, int turns)
    {
        TurnResult turn = Game.Start(settings);
        List<GameState> states = [];
        List<IReadOnlyDictionary<Hexagon, Command>> played = [];
        for (int i = 0; i < turns && !Standing.Of(turn.State).IsGameOver; i++)
        {
            IReadOnlyDictionary<Hexagon, Command> commands = bot.GetCommands(FogOfWar.GetPlayerGameState(turn, Player));
            states.Add(turn.State);
            played.Add(commands);
            TurnAttempt attempt = Game.PlayTurn(turn.State, new Dictionary<string, IReadOnlyDictionary<Hexagon, Command>>()
            {
                { Player, commands },
                { Opponent, ScriptedBot.NoCommands }
            });
            turn = attempt.Value.ShouldBeOfType<TurnResult>();
        }
        states.Add(turn.State);
        return (states, played);
    }

    private static int DotsLeaving(IReadOnlyDictionary<Hexagon, Command> commands, Hexagon hexagon)
    {
        return commands.TryGetValue(hexagon, out Command? command) ? command.Movements.Sum(x => x.Army.Dot) : 0;
    }

    [Test]
    public void SpaceRunningOut_IsOrderedAnAxisInTime()
    {
        // The plane gives 10 space, the 5 dots take 5, and the plane trains one dot per turn while
        // harvesters are missing. Without an axis the space ends after 5 turns.
        GameSettings settings = CreateSettings(startHexagonMatter: 100000);

        var (_, commands) = Play(settings, new RuleBot(1), turns: 7);

        commands.ShouldContain(x => x.Values.Any(command => command.Construction.Axis > 0));
        commands.ShouldAllBe(x => x[_start].Training.Dot == 1);
    }

    [Test]
    public void HexagonWithMatter_KeepsItsHarvesters()
    {
        // The center is worth claiming, so one dot leaves early as the pioneer; the others stay.
        GameSettings settings = CreateSettings(startHexagonMatter: 3000, centerMatter: 10000);

        var (states, commands) = Play(settings, new RuleBot(1), turns: 40);

        int leftWithMatter = commands
            .Where((_, turn) => states[turn].RemainingMatter[_start] > 0)
            .Sum(x => DotsLeaving(x, _start));
        leftWithMatter.ShouldBe(1);
    }

    [Test]
    public void FreeHexagonWithMatter_IsClaimedWithAPlane()
    {
        GameSettings settings = CreateSettings(startHexagonMatter: 3000, centerMatter: 10000);

        var (states, _) = Play(settings, new RuleBot(1), turns: 40);

        states[^1].PlayerStates[Player].Compounds.GetValueOrDefault(_center).Plane.ShouldBe((short)1);
    }

    [Test]
    public void EmptyHexagon_SendsItsDotsToTheNextHexagonWithAPlane()
    {
        GameSettings settings = CreateSettings(startHexagonMatter: 3000, centerMatter: 10000);

        var (states, _) = Play(settings, new RuleBot(1), turns: 60);

        GameState last = states[^1];
        last.RemainingMatter[_start].ShouldBe(0);
        last.PlayerStates[Player].Armies.GetValueOrDefault(_start).Dot.ShouldBe((short)0);
        last.PlayerStates[Player].Armies[_center].Dot.ShouldBeGreaterThan((short)5);
    }

    /// <summary>
    /// A dot of the player waits on the free center, and the start hexagon still lacks harvesters.
    /// </summary>
    private static PlayerGameState DotWaitingForAPlane(int startMatter)
    {
        GameSettings settings = CreateSettings(startHexagonMatter: 10000, centerMatter: 10000, startMatter);
        GameState state = Game.Start(settings).State.PlayTurn(new Dictionary<string, IReadOnlyDictionary<Hexagon, Command>>()
        {
            { Player, new CommandsBuilder().Move(_start, _center, Army.FromUnit(Unit.Dot, 1)).ToImmutable() }
        });
        return FogOfWar.GetPlayerGameState(state, Player);
    }

    [Test]
    public void PlaneThatTheMatterDoesNotPay_IsSavedForWithoutTrainingADot()
    {
        PlayerGameState view = DotWaitingForAPlane(startMatter: 200);

        IReadOnlyDictionary<Hexagon, Command> commands = new RuleBot(1).GetCommands(view);

        view.PlayerState.Matter.ShouldBeLessThan(Costs.Construction(view.GameSettings, Building.Plane).Matter);
        view.PlayerState.Matter.ShouldBeGreaterThanOrEqualTo(Costs.Training(view.GameSettings, Unit.Dot).Matter);
        commands.Values.ShouldAllBe(x => x.Training.IsEmpty && x.Construction.IsEmpty);
    }

    [Test]
    public void PlaneThatTheMatterPays_IsOrderedBeforeTheDots()
    {
        PlayerGameState view = DotWaitingForAPlane(startMatter: 1000);

        IReadOnlyDictionary<Hexagon, Command> commands = new RuleBot(1).GetCommands(view);

        commands[_center].Construction.ShouldBe(Compound.FromBuilding(Building.Plane, 1));
        commands[_start].Training.Dot.ShouldBe((short)1);
    }


    private static IEnumerable<Army> FighterMovements(IEnumerable<IReadOnlyDictionary<Hexagon, Command>> commands)
    {
        return commands
            .SelectMany(x => x.Values)
            .SelectMany(x => x.Movements)
            .Select(x => x.Army with { Dot = 0 })
            .Where(x => !x.IsEmpty);
    }

    [Test]
    public void HexagonWithIncome_GetsATrainingBuildingAtHome()
    {
        GameSettings settings = CreateSettings(startHexagonMatter: 100000);

        var (_, commands) = Play(settings, new RuleBot(1), turns: 1);

        Compound construction = commands[0][_start].Construction;
        (construction.Pyramid + construction.Dome + construction.Cube).ShouldBe(1);
    }

    [Test]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    public void OpponentThatTrainsOnlySquares_IsAnsweredWithTheBuildingOfTheirCounter(int seed)
    {
        // The buildings of the opponent are in sight two hexagons away: two cubes. Circles beat squares.
        GameSettings settings = CreateSettings(startHexagonMatter: 100000, opponentCompound: new Compound() { Plane = 1, Cube = 2 });

        var (_, commands) = Play(settings, new RuleBot(seed), turns: 1);

        commands[0][_start].Construction[GameSettings.TrainingBuilding(Unit.Circle)].ShouldBe((short)1);
    }

    [Test]
    public void Scout_WatchesTheBuildingsOfTheOpponentFromBeyondTheSightOfItsUnits()
    {
        // Five hexagons in a line: the buildings are seen two hexagons away, units one. The post
        // is the hexagon two away from the opponent. One dot more than harvest is the scout.
        Hexagon start = new(-3, 0);
        Hexagon post = new(-1, 0);
        GameSettings settings = TestSettings.Create(
            Maps.Line(-3, 1)
                .SetItem(start, Maps.Start(Player, 100000, army: new Army() { Dot = (short)(Maps.MaxHarvestingUnits.Dot + 1) }))
                .SetItem(new Hexagon(1, 0), Maps.Start(Opponent, matter: 0)),
            TestSettings.DefaultStartMatter);

        var (states, _) = Play(settings, new RuleBot(1, new RuleBotOptions() { Scout = true }), turns: 6);

        states[^1].PlayerStates[Player].Armies.GetValueOrDefault(post).ShouldBe(new Army() { Dot = 1 });
    }

    [Test]
    public void ArmyThatWinsClearly_RazesTheOpponent()
    {
        // Without matter nothing is trained: 12 squares against the 5 dots of the opponent.
        GameSettings settings = CreateSettings(startHexagonMatter: 0, startMatter: 0, army: new Army() { Square = 12, Dot = 5 });

        var (states, _) = Play(settings, new RuleBot(1), turns: 10);

        states[^1].PlayerStates[Opponent].Compounds.Values.ShouldAllBe(x => x.IsEmpty);
    }

    [Test]
    public void ArmyThatWinsOnTheWay_PassesAHexagonWithUnitsOfSomebodyElse()
    {
        // The only way to the opponent leads through the center, where a neutral dot stands.
        GameSettings settings = CreateSettings(startHexagonMatter: 100000, army: new Army() { Square = 12, Dot = 5 }, centerGuard: new Army() { Dot = 1 });

        var (states, _) = Play(settings, new RuleBot(1), turns: 10);

        states[^1].PlayerStates[Opponent].Compounds.Values.ShouldAllBe(x => x.IsEmpty);
    }

    [Test]
    public void ArmyThatWouldLose_StaysAtHome()
    {
        GameSettings settings = CreateSettings(startHexagonMatter: 100000, army: new Army() { Square = 3, Dot = 5 }, opponentArmy: new Army() { Triangle = 10, Circle = 10, Square = 10 });

        var (_, commands) = Play(settings, new RuleBot(1), turns: 5);

        FighterMovements(commands).ShouldBeEmpty();
    }

    [Test]
    public void GuardOnAHexagonWorthAPlane_IsClearedByTheSmallestGroupThatWinsClearly()
    {
        // 1 square against 3 dots (0.75) falls, 2 squares (2.83) lose 1 and keep half. The
        // opponent is out of sight, the 10 squares left at home are safe.
        GameSettings settings = CreateSettings(startHexagonMatter: 100000, centerMatter: 10000, army: new Army() { Square = 12, Dot = 5 },
            opponentArmy: new Army() { Triangle = 10, Circle = 10, Square = 10 }, centerGuard: new Army() { Dot = 3 });

        var (_, commands) = Play(settings, new RuleBot(1), turns: 1);

        FighterMovements(commands).ShouldHaveSingleItem().ShouldBe(new Army() { Square = 2 });
        commands[0][_start].Movements.ShouldContain(x => x.Destination == _center && x.Army.Square == 2);
    }

    [Test]
    public void NothingLeftToHarvest_SendsTheDotsToAttackToo()
    {
        GameSettings settings = CreateSettings(startHexagonMatter: 0, startMatter: 0);

        var (_, commands) = Play(settings, new RuleBot(1), turns: 1);

        commands[0][_start].Movements.ShouldHaveSingleItem().ShouldBe(new MovementOrder() { Destination = _center, Army = new Army() { Dot = 5 } });
    }
    [Test]
    public void SameSeed_PlaysTheSameMatch()
    {
        GameSettings settings = DefaultSettings.Create(MapGeneratorOptions.Expansions);
        MatchLimits limits = new() { MaxTurns = 300 };
        Dictionary<string, IBot> Bots() => new() { { Player, new RuleBot(1) }, { Opponent, new RuleBot(2) } };

        MatchResult first = Match.Play(settings, Bots(), limits);
        MatchResult second = Match.Play(settings, Bots(), limits);

        second.ShouldBe(first);
    }

    [Test]
    public void MatchesAgainstEveryBot_IssueOnlyValidCommandsOnEveryMapType()
    {
        MapGeneratorOptions[] maps = [MapGeneratorOptions.HomeOnly, MapGeneratorOptions.Expansions, MapGeneratorOptions.Guarded];
        MatchLimits limits = new() { MaxTurns = 300 };

        foreach (MapGeneratorOptions map in maps)
        {
            for (int seed = 1; seed <= 2; seed++)
            {
                GameSettings settings = DefaultSettings.Create(map with { Seed = seed });
                foreach (BotEntry opponent in BotCatalog.All)
                {
                    Dictionary<string, IBot> bots = new() { { Player, new RuleBot(seed) }, { Opponent, opponent.Create(-seed) } };

                    // Invalid commands of a bot throw.
                    Should.NotThrow(() => Match.Play(settings, bots, limits), $"map {Array.IndexOf(maps, map)}, seed {seed}, against {opponent.Name}");
                }
            }
        }
    }
}
