using System.Text.Json;
using Simulturn.Bots;
using Simulturn.Bots.Catalog;
using Simulturn.Bots.Test;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;
using Simulturn.Lab.Arena;
using Simulturn.Lab.Replay;
using Simulturn.Test.Common;

namespace Simulturn.Lab.Test;

public sealed class ArenaStudyTest
{
    private static readonly Army _twentySquares = new() { Square = 20 };

    /// <summary>
    /// A line of 5 hexagons. The players start on (-1,0) and (1,0) with 20 squares each, which
    /// cross to the other start in one turn, and have a free hexagon behind them.
    /// </summary>
    private static GameSettings LineSettings(int seed, int matter)
    {
        return TestSettings.Create(Maps.Line(-2, 2)
            .SetItem(new Hexagon(-1, 0), Maps.Start("Player01", matter: matter, army: _twentySquares))
            .SetItem(new Hexagon(1, 0), Maps.Start("Player02", matter: 0, army: _twentySquares))) with
        {
            Seed = seed,
            MovementRange = new Army() { Triangle = 1, Circle = 1, Square = 2, Dot = 1 }
        };
    }

    /// <summary>
    /// Nobody harvests on the line, so the matter only makes the games of two seeds different ones.
    /// </summary>
    private static readonly ArenaMap _line = new("Line", seed => LineSettings(seed, matter: seed));

    /// <summary>
    /// The same map whatever the seed.
    /// </summary>
    private static readonly ArenaMap _sameLine = new("Line", seed => LineSettings(seed, matter: 0));

    private static Hexagon StartOf(PlayerGameState view)
    {
        return view.PlayerState.Armies.Keys.Single();
    }

    /// <summary>
    /// Sends all squares into the start of the opponent on the first turn.
    /// </summary>
    private static readonly BotEntry _attacker = new("attacker", _ => ScriptedBot.OnFirstTurn(view =>
        ScriptedBot.Move(StartOf(view), new Hexagon((short)-StartOf(view).X, 0), _twentySquares)));

    /// <summary>
    /// Leaves its start undefended on the first turn and so loses to the attacker.
    /// </summary>
    private static readonly BotEntry _deserter = new("deserter", _ => ScriptedBot.OnFirstTurn(view =>
        ScriptedBot.Move(StartOf(view), new Hexagon((short)(2 * StartOf(view).X), 0), _twentySquares)));

    private static readonly BotEntry _cheater = new("cheater", _ => new ScriptedBot(view =>
        new Dictionary<Hexagon, Command>() { { StartOf(view), new Command() { Training = new Army() { Square = 1 } } } }));

    private static readonly ImmutableArray<BotEntry> _bots = [_attacker, _deserter, _cheater, .. BotCatalog.All];
    private static readonly ImmutableArray<ArenaMap> _maps = [_line];
    private static readonly MatchLimits _limits = new() { StallTurns = 5, MaxTurns = 50 };

    private static ArenaOptions Options(params string[] bots)
    {
        return new ArenaOptions() { Bots = [.. bots], Maps = ["Line"], MapSeeds = 4, Limits = _limits };
    }

    [Test]
    public void FirstBot_WinsEveryGameFromBothSeatsWhenItIsTheStronger()
    {
        ArenaResult result = ArenaStudy.Run(Options("attacker", "deserter"), _bots, _maps);

        result.Rows.ShouldBe([
            new ArenaRow(["attacker", "deserter"], "Line", Seat: 1, Wins: [4, 0], Draws: 0, AverageTurns: 1),
            new ArenaRow(["attacker", "deserter"], "Line", Seat: 2, Wins: [4, 0], Draws: 0, AverageTurns: 1)
        ]);
        result.Rows[0].WinRates.Select(x => x.Rate).ShouldBe([1, 0]);
    }

    [Test]
    public void SecondBot_WinsEveryGameFromBothSeatsWhenItIsTheStronger()
    {
        ArenaResult result = ArenaStudy.Run(Options("deserter", "attacker"), _bots, _maps);

        result.Rows.ShouldBe([
            new ArenaRow(["deserter", "attacker"], "Line", Seat: 1, Wins: [0, 4], Draws: 0, AverageTurns: 1),
            new ArenaRow(["deserter", "attacker"], "Line", Seat: 2, Wins: [0, 4], Draws: 0, AverageTurns: 1)
        ]);
    }

    [Test]
    public void IdleBots_DrawEveryGameByStall()
    {
        ArenaResult result = ArenaStudy.Run(Options("idle", "idle"), _bots, _maps);

        result.Rows.ShouldBe([
            new ArenaRow(["idle", "idle"], "Line", Seat: 1, Wins: [0, 0], Draws: 4, AverageTurns: 5),
            new ArenaRow(["idle", "idle"], "Line", Seat: 2, Wins: [0, 0], Draws: 4, AverageTurns: 5)
        ]);
    }

    [Test]
    public void ThreeBots_PlayEveryPairingOnEverySeat()
    {
        ArenaResult result = ArenaStudy.Run(Options("attacker", "deserter", "idle"), _bots, _maps);

        result.Rows.Select(x => (x.Bots[0], x.Bots[1], x.Seat)).ShouldBe([
            ("attacker", "deserter", 1), ("attacker", "deserter", 2),
            ("attacker", "idle", 1), ("attacker", "idle", 2),
            ("deserter", "idle", 1), ("deserter", "idle", 2)
        ]);
        result.Rows.ShouldAllBe(x => x.Games == 4);
    }

    [Test]
    public void SameOptions_GiveTheSameResult()
    {
        ArenaOptions options = Options("attacker", "deserter", "idle");

        ArenaResult first = ArenaStudy.Run(options, _bots, _maps);
        ArenaResult second = ArenaStudy.Run(options, _bots, _maps);

        JsonSerializer.Serialize(second).ShouldBe(JsonSerializer.Serialize(first));
        JsonSerializer.Serialize(second.Games).ShouldBe(JsonSerializer.Serialize(first.Games));
    }

    [Test]
    public void Run_KeepsEveryGameWithItsKeyAndHowItEnded()
    {
        ArenaResult result = ArenaStudy.Run(Options("attacker", "deserter") with { MapSeeds = 2 }, _bots, _maps);

        result.Games.Select(x => x.Key).ShouldBe([
            new ArenaGameKey(["attacker", "deserter"], "Line", MapSeed: 1, Seat: 1),
            new ArenaGameKey(["attacker", "deserter"], "Line", MapSeed: 1, Seat: 2),
            new ArenaGameKey(["attacker", "deserter"], "Line", MapSeed: 2, Seat: 1),
            new ArenaGameKey(["attacker", "deserter"], "Line", MapSeed: 2, Seat: 2)
        ]);
        result.Games.ShouldAllBe(x => x.Winner == 0 && x.End == MatchEnd.Victory && x.Turns == 1);
    }

    [Test]
    public void GameWithoutAWinner_HasNoWinnerAndTheEndOfTheMatch()
    {
        ArenaResult result = ArenaStudy.Run(Options("idle", "idle"), _bots, _maps);

        result.Games.Length.ShouldBe(8);
        result.Games.ShouldAllBe(x => x.Winner == null && x.End == MatchEnd.Stall && x.Turns == 5);
    }

    [Test]
    public void GameOfARun_HasTheLedgersItsReplayEndsWith()
    {
        ArenaGameKey key = new(["deserter", "attacker"], "Line", MapSeed: 3, Seat: 2);
        ArenaResult result = ArenaStudy.Run(Options("deserter", "attacker"), _bots, _maps);

        PlayedGame replay = ArenaStudy.Replay(key, _limits, _bots, _maps);

        ArenaGameResult game = result.Games.Single(x => x.Key == key);
        game.Winner.ShouldBe(1);
        game.Ledgers[0].Destroyed.ShouldBe(350);
        game.Ledgers[1].Razed.ShouldBe(350);
        game.Ledgers.ShouldBe(replay.Turns[^1].Ledgers);
        game.RemainingMatter.ShouldBe(replay.Turns[^1].RemainingMatter);
    }

    [Test]
    public void GamesCsv_HasALinePerGameAndBotWithTheWinnerOfTheGame()
    {
        ArenaResult result = ArenaStudy.Run(Options("attacker", "deserter") with { MapSeeds = 1 }, _bots, _maps);

        string[] lines = ArenaTable.RenderGamesCsv(result).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        lines.Length.ShouldBe(1 + 2 * 2);
        lines[0].Split(',').Length.ShouldBe(10 + LedgerEntries.All.Length);
        lines[1].ShouldStartWith("attacker,deserter,Line,1,1,Victory,1,1,attacker,attacker,");
        lines[2].ShouldStartWith("attacker,deserter,Line,1,1,Victory,1,1,attacker,deserter,");
        lines.Skip(1).ShouldAllBe(x => x.Split(',').Length == lines[0].Split(',').Length);
    }

    [Test]
    public void GamesThatGoTheSameWay_AreCountedOnce()
    {
        ArenaResult result = ArenaStudy.Run(Options("attacker", "deserter"), _bots, [_sameLine]);

        result.Rows.ShouldBe([
            new ArenaRow(["attacker", "deserter"], "Line", Seat: 1, Wins: [1, 0], Draws: 0, AverageTurns: 1, Repeats: 3),
            new ArenaRow(["attacker", "deserter"], "Line", Seat: 2, Wins: [1, 0], Draws: 0, AverageTurns: 1, Repeats: 3)
        ]);
        result.Games.Select(x => (x.Key.MapSeed, x.Key.Seat)).ShouldBe([(1, 1), (1, 2)]);
    }

    [Test]
    public void Run_PlaysTheMapSeedsFromTheFirstOneOn()
    {
        ArenaResult result = ArenaStudy.Run(Options("attacker", "deserter") with { MapSeeds = 2, FirstMapSeed = 501 }, _bots, _maps);

        result.Games.Select(x => (x.Key.MapSeed, x.Key.Seat)).ShouldBe([(501, 1), (501, 2), (502, 1), (502, 2)]);
    }

    [Test]
    public void NumberOfThreads_ChangesNothingAboutTheResult()
    {
        ArenaOptions options = Options("attacker", "deserter", "idle");

        ArenaResult onOne = ArenaStudy.Run(options with { Threads = 1 }, _bots, _maps);
        ArenaResult onAll = ArenaStudy.Run(options, _bots, _maps);

        JsonSerializer.Serialize(onOne.Games).ShouldBe(JsonSerializer.Serialize(onAll.Games));
        onOne.Rows.ShouldBe(onAll.Rows);
    }

    [Test]
    public void BotWithInvalidCommands_FailsTheRunAndNamesTheGame()
    {
        var exception = Should.Throw<ArenaGameException>(() => ArenaStudy.Run(Options("idle", "cheater"), _bots, _maps));

        exception.InnerException.ShouldBeOfType<InvalidBotCommandsException>();
        exception.Message.ShouldContain("idle on seat");
        exception.Message.ShouldContain("against cheater on map Line with seed");
    }

    [Test]
    public void Replay_PlaysTheGameOfTheRunAndKeepsTheLedgersOfEveryTurn()
    {
        PlayedGame replay = ArenaStudy.Replay(new ArenaGameKey(["deserter", "attacker"], "Line", MapSeed: 3, Seat: 2), _limits, _bots, _maps);

        // The deserter sits on seat 2 and is Player02. The attacker destroys its plane in the first turn.
        replay.Result.ShouldBe(MatchResult.WonBy("Player01", 1));
        replay.Turns.Select(x => x.Turn).ShouldBe([(ushort)0, (ushort)1]);
        replay.Turns[0].Ledgers[0].Destroyed.ShouldBe(0);
        replay.Turns[1].Ledgers[0].Destroyed.ShouldBe(350);
        replay.Turns[1].Ledgers[0].Buildings.ShouldBe(0);
        replay.Turns[1].Ledgers[1].Razed.ShouldBe(350);
        replay.Turns[1].Ledgers[1].Buildings.ShouldBe(350);
    }

    [Test]
    public void ReplayTable_NamesTheWinnerByItsBot()
    {
        PlayedGame replay = ArenaStudy.Replay(new ArenaGameKey(["deserter", "attacker"], "Line", MapSeed: 3, Seat: 2), _limits, _bots, _maps);

        ReplayTable.Render(replay).ShouldContain("Victory of attacker after 1 turns");
    }

    [Test]
    public void Replay_KeepsWhatTheBotsHoldAndTheDestructionsByTheirPlace()
    {
        PlayedGame replay = ArenaStudy.Replay(new ArenaGameKey(["deserter", "attacker"], "Line", MapSeed: 3, Seat: 2), _limits, _bots, _maps);

        replay.Turns[0].Holdings[0].PlaneHexagons.ShouldBe(1);
        replay.Turns[1].Holdings[0].Buildings.IsEmpty.ShouldBeTrue();
        replay.Turns[1].Destructions.ShouldHaveSingleItem().ShouldSatisfyAllConditions(
            x => x.Attacker.ShouldBe(1),
            x => x.Owner.ShouldBe(0),
            x => x.Buildings.Plane.ShouldBe((short)1));
        ReplayTable.RenderCourse(replay, every: 10).ShouldContain("t1 attacker destroys Plane 1 Axis 0 Dome 0 Pyramid 0 Cube 0 of deserter");
    }

    [Test]
    public void ReplayCsv_NamesEveryTypeAndTakesTheIncomeFromTheLedgers()
    {
        PlayedGame replay = ArenaStudy.Replay(new ArenaGameKey(["deserter", "attacker"], "Line", MapSeed: 3, Seat: 2), _limits, _bots, _maps);

        string[] lines = ReplayTable.RenderCsv(replay).Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

        List<string> columns = [.. lines[0].Split(',')];
        columns.ShouldContain("TriangleCount");
        columns.ShouldContain("DotCount");
        columns.ShouldContain("BuildingCount");
        int income = columns.IndexOf("Income");
        int turn = columns.IndexOf("Turn");
        foreach (string line in lines.Skip(1))
        {
            string[] values = line.Split(',');
            int place = replay.Game.Key.Bots.Places.Single(x => replay.Game.Key.Bots[x] == values[columns.IndexOf("Bot")]);
            int index = int.Parse(values[turn], System.Globalization.CultureInfo.InvariantCulture);
            int expected = index == 0 ? 0 : replay.Turns[index].Ledgers[place].Harvested - replay.Turns[index - 1].Ledgers[place].Harvested;
            int.Parse(values[income], System.Globalization.CultureInfo.InvariantCulture).ShouldBe(expected);
        }
    }

    [Test]
    public void Run_AMapWhoseSettingsDoNotCarryTheMapSeed_Throws()
    {
        ArenaMap seedless = new("Line", _ => LineSettings(seed: 1, matter: 0));

        Should.Throw<ArgumentException>(() => ArenaStudy.Run(Options("idle", "idle"), _bots, [seedless]));
    }

    [Test]
    public void Replay_OfAGameWithThreeBots_Throws()
    {
        Should.Throw<ArgumentException>(() => ArenaStudy.Replay(new ArenaGameKey(["deserter", "attacker", "idle"], "Line", MapSeed: 1, Seat: 1), _limits, _bots, _maps));
    }

    [Test]
    public void Replay_OfAnUnknownSeat_Throws()
    {
        Should.Throw<ArgumentException>(() => ArenaStudy.Replay(new ArenaGameKey(["deserter", "attacker"], "Line", MapSeed: 1, Seat: 3), _limits, _bots, _maps));
    }

    [Test]
    public void UnknownBot_Throws()
    {
        Should.Throw<ArgumentException>(() => ArenaStudy.Run(Options("attacker", "nobody"), _bots, _maps));
    }

    [Test]
    public void UnknownMap_Throws()
    {
        ArenaOptions options = Options("attacker", "deserter") with { Maps = ["Nowhere"] };

        Should.Throw<ArgumentException>(() => ArenaStudy.Run(options, _bots, _maps));
    }

    [Test]
    public void SingleBot_Throws()
    {
        Should.Throw<ArgumentException>(() => ArenaStudy.Run(Options("attacker"), _bots, _maps));
    }

    [Test]
    public void BotsOfTheCatalog_PlayOnEveryStandardMapOfTheArena()
    {
        ArenaOptions options = new()
        {
            Bots = [.. BotCatalog.All.Select(x => x.Name), BotCatalog.All[0].Name],
            Maps = [.. ArenaMaps.Standard.Select(x => x.Name)],
            MapSeeds = 2,
            Limits = new MatchLimits() { StallTurns = 5, MaxTurns = 60 }
        };

        ArenaResult result = ArenaStudy.Run(options, BotCatalog.All, ArenaMaps.All);

        result.Rows.Select(x => x.Map).Distinct().ShouldBe(["HomeOnly", "Expansions", "Guarded"]);
        result.Rows.ShouldAllBe(x => x.Games + x.Repeats == 2);
        result.EngineVersion.ShouldNotBeNullOrWhiteSpace();
    }

    [Test]
    public void NearAndVariedMaps_GiveAnotherGameForEverySeed()
    {
        ArenaOptions options = new()
        {
            Bots = ["rules", "rules-matter"],
            Maps = [.. ArenaMaps.Near.Concat(ArenaMaps.Varied).Select(x => x.Name)],
            MapSeeds = 4,
            Limits = new MatchLimits() { StallTurns = 5, MaxTurns = 60 }
        };

        ArenaResult result = ArenaStudy.Run(options, BotCatalog.All, ArenaMaps.All);

        result.Rows.Select(x => x.Map).Distinct().ShouldBe(["NearHomeOnly", "NearExpansions", "NearGuarded", "VariedHomeOnly", "VariedExpansions", "VariedGuarded"]);
        result.Rows.ShouldAllBe(x => x.Games == 4);
    }

    [Test]
    public void CrossTable_ShowsEveryBotAgainstEveryOtherTheStrongestFirst()
    {
        ArenaResult result = ArenaStudy.Run(Options("deserter", "idle", "attacker"), _bots, _maps);

        string[] lines = ArenaTable.RenderCross(result).Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

        string[][] cells = [.. lines.Skip(1).Select(x => x.Replace(" %", "%", StringComparison.Ordinal).Split(' ', StringSplitOptions.RemoveEmptyEntries))];
        cells[0].ShouldBe(["attacker", "deserter", "idle", "all"]);
        cells[1].ShouldBe(["attacker", "-", "100%", "0%", "50%"]);
        cells[2].ShouldBe(["deserter", "0%", "-", "0%", "0%"]);
        cells[3].ShouldBe(["idle", "0%", "0%", "-", "0%"]);
    }

    [Test]
    public void Table_ShowsEveryRow()
    {
        ArenaResult result = ArenaStudy.Run(Options("attacker", "deserter"), _bots, _maps);

        string table = ArenaTable.Render(result);

        table.ShouldContain("attacker against deserter");
        table.Split('\n').Count(x => x.TrimStart().StartsWith("Line", StringComparison.Ordinal)).ShouldBe(2);
    }
}
