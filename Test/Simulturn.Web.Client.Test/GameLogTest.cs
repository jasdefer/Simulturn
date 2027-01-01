using System.Collections.Immutable;
using System.Reflection;
using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Web.Client.GameTable;
using Simulturn.Web.Client.Sheets;
using static Simulturn.Web.Client.Test.TestGames;

namespace Simulturn.Web.Client.Test;

public sealed class GameLogTest
{
    private static readonly Hexagon _field = new(4, 0);

    // An order is told once it is finished, who moved not at all, and the matter and the prices are no event.
    private static readonly string[] _leftOut =
    [
        nameof(PlayerActivityReport.TrainingOrders),
        nameof(PlayerActivityReport.ConstructionOrders),
        nameof(PlayerActivityReport.ResearchOrders),
        nameof(PlayerActivityReport.Movements),
        nameof(PlayerActivityReport.MatterBefore),
        nameof(PlayerActivityReport.MatterAfter),
        nameof(PlayerActivityReport.TrainingPrices),
        nameof(PlayerActivityReport.ConstructionPrices)
    ];

    [Test]
    public void Of_ATurn_TellsWhatCameInAndWhatWasFinished()
    {
        LoggedTurn turn = Turn(Log(Did(new PlayerActivityReport()
        {
            Incomes = ImmutableDictionary<Hexagon, IncomeReport>.Empty
                .Add(Home, new IncomeReport(new Army() { Dot = 5 }, 50))
                .Add(_field, new IncomeReport(new Army() { Dot = 1 }, 10)),
            CompletedTrainings = ImmutableDictionary<Hexagon, Army>.Empty.Add(Home, new Army() { Dot = 1 }).Add(_field, new Army() { Dot = 1, Square = 1 }),
            CompletedConstructions = ImmutableDictionary<Hexagon, Compound>.Empty.Add(Home, new Compound() { Cube = 1 }),
            CompletedResearches = ImmutableDictionary<Hexagon, ResearchReport>.Empty.Add(Home, new ResearchReport(Upgrade.TriangleExponent, 1))
        })), 1);

        turn.Income.ShouldBe(60);
        turn.Matter.ShouldBe(FarApart.PlayerStates[You].Matter);
        turn.Trained.ShouldBe(new Army() { Dot = 2, Square = 1 });
        turn.Built.ShouldBe(new Compound() { Cube = 1 });
        turn.Researched.ShouldBe([Upgrade.TriangleExponent]);
        turn.Fields.ShouldBeEmpty();
        turn.Field.ShouldBeNull();
    }

    /// <summary>
    /// Whatever a report can hold is told by the log or left out on purpose. Without this the log would say
    /// that nothing happened in a turn of which it only does not know something new.
    /// </summary>
    [Test]
    public void Of_EverythingAReportHolds_IsToldOrLeftOutOnPurpose()
    {
        IEnumerable<string> held = typeof(PlayerTurnReport).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.Name != nameof(PlayerTurnReport.Activity))
            .Concat(typeof(PlayerActivityReport).GetProperties(BindingFlags.Public | BindingFlags.Instance))
            .Select(property => property.Name);

        Told().Keys.Concat(_leftOut).Order().ShouldBe(held.Order());
    }

    [Test]
    public void Of_WhatIsTold_MakesATurnThatIsNotQuietAlone()
    {
        foreach ((string name, TurnReport report) in Told())
        {
            GameLog.At(Log(report), 1).Value.ShouldBeOfType<LoggedTurn>(name);
        }
    }

    [Test]
    public void Of_WhatHappenedOnOneField_IsToldTogether()
    {
        TurnReport report = Fight(Home, You, Opponent) with
        {
            Destructions = [Destruction(Home, owner: You)],
            Activities = Activity(You, new PlayerActivityReport()
            {
                CanceledTrainings = ImmutableDictionary<Hexagon, Army>.Empty.Add(Home, new Army() { Dot = 2 }),
                CanceledConstructions = ImmutableDictionary<Hexagon, Compound>.Empty.Add(Home, new Compound() { Cube = 1 }),
                CanceledResearches = ImmutableDictionary<Hexagon, Upgrade>.Empty.Add(Home, Upgrade.TriangleExponent)
            })
        };

        FieldEvent happened = Turn(Log(Quiet, report), 2).Fields.ShouldHaveSingleItem();

        happened.Turn.ShouldBe(2);
        happened.Hexagon.ShouldBe(Home);
        happened.Viewer.ShouldBe(new SeatedPlayer(You));
        happened.Fight.ShouldBe(report.Fights[Home]);
        happened.Destructions.ShouldBe(report.Destructions);
        happened.Canceled.ShouldBe(new CanceledOrders(new Army() { Dot = 2 }, new Compound() { Cube = 1 }, Upgrade.TriangleExponent));
    }

    [Test]
    public void Of_TwoFieldsInOneTurn_IsOneEntryAndLooksAtTheFightFirst()
    {
        TurnReport report = Fight(_field, You, Neutral.Id) with { Destructions = [Destruction(Home, owner: You)] };

        ImmutableArray<LogEntry> log = Log(report);

        log.Length.ShouldBe(2);
        Turn(log, 1).Fields.Select(happened => happened.Hexagon).ShouldBe([Home, _field]);
        Turn(log, 1).Field.ShouldBe(_field);
    }

    [Test]
    public void Of_WhatAnOpponentDidAlone_IsNotTold()
    {
        TurnReport report = TurnReport.Empty with
        {
            Activities = Activity(Opponent, new PlayerActivityReport()
            {
                Incomes = ImmutableDictionary<Hexagon, IncomeReport>.Empty.Add(_field, new IncomeReport(new Army() { Dot = 1 }, 10)),
                CompletedTrainings = ImmutableDictionary<Hexagon, Army>.Empty.Add(_field, new Army() { Dot = 1 }),
                CanceledTrainings = ImmutableDictionary<Hexagon, Army>.Empty.Add(_field, new Army() { Dot = 1 })
            })
        };

        GameLog.At(Log(report), 1).Value.ShouldBe(new QuietTurns(1, 1));
    }

    [Test]
    public void Of_WhatWasOrderedAndWhoMoved_IsNotTold()
    {
        TurnReport report = Did(new PlayerActivityReport()
        {
            TrainingOrders = ImmutableDictionary<Hexagon, Army>.Empty.Add(Home, new Army() { Dot = 1 }),
            Movements = [new MovementReport(Home, _field, new Army() { Dot = 1 })]
        });

        GameLog.At(Log(report), 1).Value.ShouldBe(new QuietTurns(1, 1));
    }

    [Test]
    public void Of_ADefeat_IsToldInItsTurn()
    {
        Turn(Log(TurnReport.Empty with { Defeats = [Opponent] }), 1).Defeated.ShouldBe([Opponent]);
    }

    [Test]
    public void Of_QuietTurnsInARow_ShareAnEntryAfterTheStart()
    {
        ImmutableArray<LogEntry> log = Log(Quiet, Quiet, Quiet, Fight(Home, You, Opponent), Quiet);

        log.Select(entry => (entry.First, entry.Last)).ShouldBe([(0, 0), (1, 3), (4, 4), (5, 5)]);
        log[0].Value.ShouldBe(new GameStart());
        log[1].Value.ShouldBe(new QuietTurns(1, 3));
    }

    [Test]
    public void At_EveryTurn_IsTheEntryThatTellsAboutIt()
    {
        ImmutableArray<LogEntry> log = Log(Quiet, Quiet, Fight(Home, You, Opponent));

        Enumerable.Range(0, 4).Select(turn => GameLog.At(log, turn).First).ShouldBe([0, 1, 1, 3]);
    }

    // What the log tells of a report, each part alone in one.
    private static Dictionary<string, TurnReport> Told() => new()
    {
        [nameof(PlayerTurnReport.Fights)] = Fight(Home, You, Opponent),
        [nameof(PlayerTurnReport.Destructions)] = TurnReport.Empty with { Destructions = [Destruction(Home, owner: You)] },
        [nameof(PlayerTurnReport.Defeats)] = TurnReport.Empty with { Defeats = [Opponent] },
        [nameof(PlayerActivityReport.Incomes)] = Did(new() { Incomes = ImmutableDictionary<Hexagon, IncomeReport>.Empty.Add(Home, new IncomeReport(new Army() { Dot = 1 }, 10)) }),
        [nameof(PlayerActivityReport.CompletedTrainings)] = Did(new() { CompletedTrainings = ImmutableDictionary<Hexagon, Army>.Empty.Add(Home, new Army() { Dot = 1 }) }),
        [nameof(PlayerActivityReport.CompletedConstructions)] = Did(new() { CompletedConstructions = ImmutableDictionary<Hexagon, Compound>.Empty.Add(Home, new Compound() { Cube = 1 }) }),
        [nameof(PlayerActivityReport.CompletedResearches)] = Did(new() { CompletedResearches = ImmutableDictionary<Hexagon, ResearchReport>.Empty.Add(Home, new ResearchReport(Upgrade.TriangleExponent, 1)) }),
        [nameof(PlayerActivityReport.CanceledTrainings)] = Did(new() { CanceledTrainings = ImmutableDictionary<Hexagon, Army>.Empty.Add(Home, new Army() { Dot = 1 }) }),
        [nameof(PlayerActivityReport.CanceledConstructions)] = Did(new() { CanceledConstructions = ImmutableDictionary<Hexagon, Compound>.Empty.Add(Home, new Compound() { Cube = 1 }) }),
        [nameof(PlayerActivityReport.CanceledResearches)] = Did(new() { CanceledResearches = ImmutableDictionary<Hexagon, Upgrade>.Empty.Add(Home, Upgrade.TriangleExponent) })
    };

    private static TurnReport Quiet => TurnReport.Empty;

    private static TurnReport Did(PlayerActivityReport activity) => TurnReport.Empty with { Activities = Activity(You, activity) };

    private static LoggedTurn Turn(ImmutableArray<LogEntry> log, int turn) => GameLog.At(log, turn).Value.ShouldBeOfType<LoggedTurn>();

    // The log after the start and a turn per report.
    private static ImmutableArray<LogEntry> Log(params TurnReport[] reports)
    {
        IEnumerable<TurnResult> turns = reports.Select((report, turn) => new TurnResult(FarApart with { Turn = (ushort)(turn + 1) }, report));
        return GameLog.Of(TestSheets.Of(You, [new TurnResult(FarApart, TurnReport.Empty), .. turns]));
    }

    private static DestructionReport Destruction(Hexagon hexagon, string owner)
    {
        return new DestructionReport(hexagon, owner == You ? Opponent : You, owner, new Compound() { Plane = 1 });
    }

    private static ImmutableDictionary<string, PlayerActivityReport> Activity(string playerId, PlayerActivityReport activity)
    {
        return ImmutableDictionary<string, PlayerActivityReport>.Empty.Add(playerId, activity);
    }
}
