using System.Collections.Frozen;
using System.Collections.Immutable;
using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;
using Simulturn.Web.Client.GameTable;
using Simulturn.Web.Client.Sheets;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.Test;

public sealed class GameLogTest
{
    private const string You = "Player01";
    private const string Opponent = "Player02";

    private static readonly Hexagon _home = new(0, 0);
    private static readonly Hexagon _field = new(4, 0);

    private static readonly GameState _start = new(DefaultSettings.Create(Maps.Line(0, 10, matter: 1000)
        .SetItem(_home, Maps.Start(You))
        .SetItem(new Hexagon(10, 0), Maps.Start(Opponent))));

    private static readonly FrozenDictionary<string, PlayerLabel> _players = PlayerLabels.SeenBy(_start.GameSettings, You);

    [Test]
    public void Of_ATurn_TellsWhatCameInAndWhatWasFinished()
    {
        LoggedTurn turn = Turn(Log(Did(new PlayerActivityReport()
        {
            Incomes = ImmutableDictionary<Hexagon, IncomeReport>.Empty
                .Add(_home, new IncomeReport(new Army() { Dot = 5 }, 50))
                .Add(_field, new IncomeReport(new Army() { Dot = 1 }, 10)),
            CompletedTrainings = ImmutableDictionary<Hexagon, Army>.Empty.Add(_home, new Army() { Dot = 1 }).Add(_field, new Army() { Dot = 1, Square = 1 }),
            CompletedConstructions = ImmutableDictionary<Hexagon, Compound>.Empty.Add(_home, new Compound() { Cube = 1 }),
            CompletedResearches = ImmutableDictionary<Hexagon, ResearchReport>.Empty.Add(_home, new ResearchReport(Upgrade.TriangleExponent, 1))
        })), 1);

        turn.Harvested.ShouldBe(60);
        turn.Matter.ShouldBe(_start.PlayerStates[You].Matter);
        turn.Trained.ShouldBe(new Army() { Dot = 2, Square = 1 });
        turn.Built.ShouldBe(new Compound() { Cube = 1 });
        turn.Researched.ShouldBe([Upgrade.TriangleExponent]);
        turn.Fields.ShouldBeEmpty();
        turn.Field.ShouldBeNull();
    }

    [Test]
    public void Of_WhatHappenedOnOneField_IsToldTogether()
    {
        TurnReport report = Fight(_home, You, Opponent) with
        {
            Destructions = [Destruction(_home, owner: You)],
            Activities = Activity(You, new PlayerActivityReport()
            {
                CanceledTrainings = ImmutableDictionary<Hexagon, Army>.Empty.Add(_home, new Army() { Dot = 2 }),
                CanceledConstructions = ImmutableDictionary<Hexagon, Compound>.Empty.Add(_home, new Compound() { Cube = 1 }),
                CanceledResearches = ImmutableDictionary<Hexagon, Upgrade>.Empty.Add(_home, Upgrade.TriangleExponent)
            })
        };

        FieldEvent happened = Turn(Log(Quiet, report), 2).Fields.ShouldHaveSingleItem();

        happened.Turn.ShouldBe(2);
        happened.Hexagon.ShouldBe(_home);
        happened.Fight.ShouldNotBeNull().Sides.Select(side => side.Player).ShouldBe([_players[You], _players[Opponent]]);
        happened.Destroyed.ShouldBe([new DestroyedBuildings(_players[You], _players[Opponent], new Compound() { Plane = 1 })]);
        happened.Canceled.ShouldBe(new CanceledOrders(_players[You], new Army() { Dot = 2 }, new Compound() { Cube = 1 }, Upgrade.TriangleExponent));
    }

    [Test]
    public void WithoutFight_KeepsWhatElseHappened()
    {
        FieldEvent more = Turn(Log(Fight(_home, You, Opponent) with { Destructions = [Destruction(_home, owner: You)] }), 1).Fields.Single();
        FieldEvent fightAlone = Turn(Log(Fight(_home, You, Opponent)), 1).Fields.Single();

        more.WithoutFight.ShouldBe(more with { Fight = null });
        fightAlone.WithoutFight.ShouldBeNull();
    }

    [Test]
    public void Of_TwoFieldsInOneTurn_IsOneEntryAndLooksAtTheFightFirst()
    {
        TurnReport report = Fight(_field, You, Neutral.Id) with { Destructions = [Destruction(_home, owner: You)] };

        ImmutableArray<LogEntry> log = Log(report);

        log.Length.ShouldBe(2);
        Turn(log, 1).Fields.Select(happened => happened.Hexagon).ShouldBe([_home, _field]);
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
            TrainingOrders = ImmutableDictionary<Hexagon, Army>.Empty.Add(_home, new Army() { Dot = 1 }),
            Movements = [new MovementReport(_home, _field, new Army() { Dot = 1 })]
        });

        GameLog.At(Log(report), 1).Value.ShouldBe(new QuietTurns(1, 1));
    }

    [Test]
    public void Of_ADefeat_IsToldInItsTurn()
    {
        Turn(Log(TurnReport.Empty with { Defeats = [Opponent] }), 1).Defeated.ShouldBe([_players[Opponent]]);
    }

    [Test]
    public void Of_QuietTurnsInARow_ShareAnEntryWithoutTheStart()
    {
        ImmutableArray<LogEntry> log = Log(Quiet, Quiet, Quiet, Fight(_home, You, Opponent), Quiet);

        log.Select(entry => (entry.First, entry.Last)).ShouldBe([(0, 0), (1, 3), (4, 4), (5, 5)]);
        log[1].Value.ShouldBe(new QuietTurns(1, 3));
    }

    [Test]
    public void At_EveryTurn_IsTheEntryThatTellsAboutIt()
    {
        ImmutableArray<LogEntry> log = Log(Quiet, Quiet, Fight(_home, You, Opponent));

        Enumerable.Range(0, 4).Select(turn => GameLog.At(log, turn).First).ShouldBe([0, 1, 1, 3]);
    }

    private static TurnReport Quiet => TurnReport.Empty;

    private static TurnReport Did(PlayerActivityReport activity) => TurnReport.Empty with { Activities = Activity(You, activity) };

    private static LoggedTurn Turn(ImmutableArray<LogEntry> log, int turn) => GameLog.At(log, turn).Value.ShouldBeOfType<LoggedTurn>();

    // The log after the start and a turn per report.
    private static ImmutableArray<LogEntry> Log(params TurnReport[] reports)
    {
        IEnumerable<TurnResult> turns = reports.Select((report, turn) => new TurnResult(_start with { Turn = (ushort)(turn + 1) }, report));
        return GameLog.Of(TestSheets.Of(You, [new TurnResult(_start, TurnReport.Empty), .. turns]), _players);
    }

    private static TurnReport Fight(Hexagon hexagon, params string[] sides)
    {
        ImmutableDictionary<string, Army> armies = sides.ToImmutableDictionary(side => side, _ => new Army() { Square = 1 });
        return TurnReport.Empty with
        {
            Fights = TurnReport.Empty.Fights.Add(hexagon, new FightReport()
            {
                Armies = armies,
                Losses = armies,
                UpgradeLevels = sides.ToImmutableDictionary(side => side, _ => ImmutableDictionary<Upgrade, byte>.Empty)
            })
        };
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
