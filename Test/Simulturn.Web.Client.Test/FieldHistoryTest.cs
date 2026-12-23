using System.Collections.Immutable;
using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;
using Simulturn.Web.Client.GameTable;

namespace Simulturn.Web.Client.Test;

public sealed class FieldHistoryTest
{
    private static readonly Hexagon _field = new(1, 0);

    private static readonly FightReport _fight = new()
    {
        Armies = ImmutableDictionary<string, Army>.Empty,
        Losses = ImmutableDictionary<string, Army>.Empty,
        UpgradeLevels = ImmutableDictionary<string, ImmutableDictionary<Upgrade, byte>>.Empty
    };

    private static readonly FightReport _laterFight = _fight with { Losses = _fight.Losses.Add("Player01", new Army() { Dot = 1 }) };

    // A fight is told on the sheet after the turn it was fought in.
    private static readonly ImmutableArray<TurnResult> _turns =
    [
        Turn(matter: 1000),
        Turn(matter: 1000),
        Turn(matter: 500, _fight),
        Turn(matter: 0),
        Turn(matter: 0, _laterFight)
    ];

    [Test]
    public void Fights_AreKnownFromTheSheetThatTellsThemTheLastOneFirst()
    {
        FieldHistory.Fights(_turns, 1, _field).ShouldBeEmpty();
        FieldHistory.Fights(_turns, 2, _field).ShouldBe([(1, _fight)]);
        FieldHistory.Fights(_turns, 4, _field).ShouldBe([(3, _laterFight), (1, _fight)]);
    }

    [Test]
    public void Fights_OnAnotherField_AreNotShown()
    {
        FieldHistory.Fights(_turns, 4, new Hexagon(0, 0)).ShouldBeEmpty();
    }

    [Test]
    public void MatterLine_EndsAtTheTurnAndTakesTheWholeGameAsItsWidth()
    {
        FieldHistory.MatterLine(_turns, 2, _field, width: 400, height: 100).ShouldBe("M0 0L100 0L200 50");
        FieldHistory.MatterLine(_turns, 4, _field, width: 400, height: 100).ShouldBe("M0 0L100 0L200 50L300 100L400 100");
    }

    private static TurnResult Turn(int matter, FightReport? fight = null)
    {
        GameState start = new(DefaultSettings.Create(Maps.Line(0, 2)
            .SetItem(new Hexagon(0, 0), Maps.Start("Player01"))
            .SetItem(new Hexagon(2, 0), Maps.Start("Player02"))));
        GameState state = start with { RemainingMatter = start.RemainingMatter.SetItem(_field, matter) };
        TurnReport report = fight is null
            ? TurnReport.Empty
            : TurnReport.Empty with { Fights = TurnReport.Empty.Fights.Add(_field, fight) };
        return new TurnResult(state, report);
    }
}
