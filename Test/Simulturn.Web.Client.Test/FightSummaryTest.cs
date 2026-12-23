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

        summary.Result.ShouldBe("Player 2 beat Player 1");
        summary.Sides.Select(side => side.Pen).ShouldBe([Pen.Second, Pen.Own]);
        summary.Sides[0].Left.ShouldBe(summary.Sides[0].Before - summary.Sides[0].Lost);
        summary.Sides[1].Left.ShouldBe(Army.Empty);
    }

    [Test]
    public void Of_EqualArmies_NobodyIsLeft()
    {
        FightSummary summary = Fight((First, new Army() { Square = 3 }), (Second, new Army() { Square = 3 }));

        summary.Result.ShouldBe("Player 1 and Player 2 wiped each other out");
    }

    [Test]
    public void Of_AFightOfThree_NamesEveryLoser()
    {
        FightSummary summary = Fight((First, new Army() { Square = 30 }), (Second, new Army() { Dot = 1 }), (Neutral.Id, new Army() { Dot = 1 }));

        summary.Result.ShouldBe("Player 1 beat Player 2 and Guard");
    }

    private static FightSummary Fight(params (string Id, Army Army)[] sides)
    {
        ImmutableDictionary<string, Combatant> combatants = sides.ToImmutableDictionary(side => side.Id, side => new Combatant() { Army = side.Army });
        return FightSummary.Of(Combat.Fight(_settings, combatants), _settings, Pens.Watching(_settings));
    }
}
