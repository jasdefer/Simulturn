using System.Collections.Immutable;
using Shouldly;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;
using Simulturn.Web.Client.GameTable;
using Simulturn.Web.Client.Signs;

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

    private static readonly ImmutableArray<TurnResult> _turns =
    [
        Turn(matter: 1000),
        Turn(matter: 1000),
        Turn(matter: 500, _fight),
        Turn(matter: 0),
        Turn(matter: 0, _fight)
    ];

    [Test]
    public void Fights_CarryTheTurnWhoseSheetShowsThemFirstTheLastOneFirst()
    {
        FightsUpTo(1).ShouldBeEmpty();
        FightsUpTo(2).ShouldBe([2]);
        FightsUpTo(4).ShouldBe([4, 2]);
    }

    [Test]
    public void Fights_OnAnotherField_AreNotShown()
    {
        History(4, new Hexagon(0, 0)).Fights.ShouldBeEmpty();
    }

    [Test]
    public void Matter_HoldsNothingAfterTheTurn()
    {
        History(2, _field).Matter.ShouldBe([1000, 1000, 500]);
    }

    [Test]
    public void MatterLine_EndsAtTheTurnAndTakesTheWholeGameAsItsWidth()
    {
        MatterLine.Path(History(2, _field), width: 400, height: 100).ShouldBe("M0 0L100 0L200 50");
        MatterLine.Path(History(4, _field), width: 400, height: 100).ShouldBe("M0 0L100 0L200 50L300 100L400 100");
    }

    private static IEnumerable<int> FightsUpTo(int turn) => History(turn, _field).Fights.Select(fight => fight.Turn);

    private static FieldHistory History(int turn, Hexagon hexagon)
    {
        return FieldHistory.Of(_turns, turn, PlayerLabels.Watching(_turns[0].State.GameSettings), hexagon);
    }

    private static TurnResult Turn(int matter, FightReport? fight = null)
    {
        GameState start = StartState.Of(DefaultSettings.Create(Maps.Line(0, 2)
            .SetItem(new Hexagon(0, 0), Maps.Start("Player01"))
            .SetItem(new Hexagon(2, 0), Maps.Start("Player02"))));
        GameState state = start with { RemainingMatter = start.RemainingMatter.SetItem(_field, matter) };
        TurnReport report = fight is null
            ? TurnReport.Empty
            : TurnReport.Empty with { Fights = TurnReport.Empty.Fights.Add(_field, fight) };
        return new TurnResult(state, report);
    }
}
