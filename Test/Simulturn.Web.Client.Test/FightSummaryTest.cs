using System.Collections.Immutable;
using Shouldly;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Setup;
using Simulturn.Web.Client.GameTable;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.Test;

public sealed class FightSummaryTest
{
    private const string First = "Player01";
    private const string Second = "Player02";

    private static readonly GameSettings _settings = DefaultSettings.Create(Maps.Line(0, 1)
        .SetItem(new Hexagon(0, 0), Maps.Start(First))
        .SetItem(new Hexagon(1, 0), Maps.Start(Second)));

    [Test]
    public void Of_AVictory_NamesTheWinnerFirstAndWhatIsLeft()
    {
        FightSummary summary = Fight((First, new Army() { Dot = 1 }), (Second, new Army() { Triangle = 9 }));

        summary.Sides.Select(side => side.Player.Name).ShouldBe(["Player 2", "Player 1"]);
        summary.Winner.ShouldBe(summary.Sides[0]);
        summary.Sides[0].Left.ShouldBe(summary.Sides[0].Before - summary.Sides[0].Lost);
        summary.Sides[1].Left.ShouldBe(Army.Empty);
    }

    [Test]
    public void Of_EqualArmies_NobodyIsLeft()
    {
        FightSummary summary = Fight((First, new Army() { Square = 3 }), (Second, new Army() { Square = 3 }));

        summary.Winner.ShouldBeNull();
    }

    [Test]
    public void Of_AFightOfThree_NamesEverySide()
    {
        FightSummary summary = Fight((First, new Army() { Square = 30 }), (Second, new Army() { Dot = 1 }), (Neutral.Id, new Army() { Dot = 1 }));

        summary.Sides.Select(side => side.Player.Name).ShouldBe(["Player 1", "Player 2", "Guard"]);
    }

    [Test]
    public void Signs_UpToTwentyUnits_ShowsEveryUnitAndTheLostOnesLast()
    {
        FightSummary summary = Told(new Army() { Triangle = 20 }, new Army() { Triangle = 8 });

        summary.StackSize.ShouldBeNull();
        summary.Signs(summary.Sides[0], Unit.Triangle).ShouldBe(
        [
            .. Enumerable.Repeat(new FightSign(Stacked: false, Lost: false), 12),
            .. Enumerable.Repeat(new FightSign(Stacked: false, Lost: true), 8)
        ]);
    }

    [Test]
    public void Signs_MoreThanTwentyUnits_StacksWhatIsLeftAndWhatIsLostApart()
    {
        FightSummary summary = Told(new Army() { Triangle = 18, Dot = 3 }, new Army() { Triangle = 11 });

        summary.StackSize.ShouldBe(5);
        summary.Signs(summary.Sides[0], Unit.Triangle).ShouldBe(
        [
            new FightSign(Stacked: true, Lost: false),
            new FightSign(Stacked: false, Lost: false),
            new FightSign(Stacked: false, Lost: false),
            new FightSign(Stacked: true, Lost: true),
            new FightSign(Stacked: true, Lost: true),
            new FightSign(Stacked: false, Lost: true)
        ]);
        summary.Signs(summary.Sides[0], Unit.Circle).ShouldBeEmpty();
    }

    [Test]
    public void StackSize_OneLargeSide_HoldsForTheWholeFight()
    {
        FightSummary summary = Fight((First, new Army() { Square = 30 }), (Second, new Army() { Dot = 6 }));

        summary.Signs(summary.Sides[1], Unit.Dot).ShouldBe([new FightSign(Stacked: true, Lost: true), new FightSign(Stacked: false, Lost: true)]);
    }

    private static FightSummary Told(Army before, Army lost) => new([new FightSide(new PlayerLabel("Player 1", Pen.Own), before, lost, before - lost)]);

    private static FightSummary Fight(params (string Id, Army Army)[] sides)
    {
        ImmutableDictionary<string, Combatant> combatants = sides.ToImmutableDictionary(side => side.Id, side => new Combatant() { Army = side.Army });
        return FightSummary.Of(Combat.Fight(_settings, combatants), PlayerLabels.Watching(_settings));
    }
}
