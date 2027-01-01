using System.Collections.Immutable;
using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Web.Client.GameTable;
using Simulturn.Web.Client.Sheets;
using static Simulturn.Web.Client.Test.TestGames;

namespace Simulturn.Web.Client.Test;

public sealed class FieldHistoryTest
{
    private static readonly Hexagon _field = new(1, 0);

    // Too far from the start of the player to be seen from there.
    private static readonly Hexagon _far = new(9, 0);

    private static readonly ImmutableArray<PlayerSheet> _sheets = TestSheets.Of(
        You,
        Turn(0, matter: 1000),
        Turn(1, matter: 1000),
        Turn(2, matter: 500, _field, You, Opponent),
        Turn(3, matter: 0),
        Turn(4, matter: 0, _field, You, Opponent),
        Turn(5, matter: 0, _far, Opponent, Neutral.Id),
        Turn(6, matter: 0));

    [Test]
    public void Before_HoldsTheTurnsBeforeTheOneThatIsLookedAtTheLastOneFirst()
    {
        History(_sheets[..3], _field).Before.ShouldBeEmpty();
        History(_sheets[..4], _field).Before.Select(happened => happened.Turn).ShouldBe([2]);
        History(_sheets, _field).Before.Select(happened => happened.Turn).ShouldBe([4, 2]);
    }

    [Test]
    public void Before_WithoutAFight_HoldsWhatWasDestroyed()
    {
        DestructionReport destruction = new(_field, AttackerId: Opponent, OwnerId: You, new Compound() { Plane = 1 });
        ImmutableArray<PlayerSheet> sheets = TestSheets.Of(
            You,
            Turn(0, matter: 1000),
            Turn(1, matter: 1000) with { Report = TurnReport.Empty with { Destructions = [destruction] } },
            Turn(2, matter: 1000));

        FieldEvent happened = History(sheets, _field).Before.ShouldHaveSingleItem();

        happened.Fight.ShouldBeNull();
        happened.Destructions.ShouldBe([destruction]);
    }

    [Test]
    public void Before_OnAnotherField_IsNotShown()
    {
        History(_sheets, new Hexagon(0, 0)).Before.ShouldBeEmpty();
    }

    [Test]
    public void Before_AFightThePlayerTookNoPartIn_IsNotShown()
    {
        History(_sheets, _far).Before.ShouldBeEmpty();
    }

    [Test]
    public void Matter_OfAFieldInSight_IsWhatItHadOnEverySheet()
    {
        History(_sheets[..4], _field).Matter.ShouldBe([1000, 1000, 500, 0]);
    }

    [Test]
    public void Matter_OfAFieldOutOfSight_StaysAsItWasKnown()
    {
        History(_sheets[..4], _far).Matter.ShouldBe([1000, 1000, 1000, 1000]);
    }

    private static FieldHistory History(IReadOnlyList<PlayerSheet> sheets, Hexagon hexagon)
    {
        return FieldHistory.Of(sheets, hexagon);
    }

    private static TurnResult Turn(ushort turn, int matter, Hexagon? fightOn = null, params string[] sides)
    {
        GameState state = FarApart with
        {
            Turn = turn,
            RemainingMatter = FarApart.RemainingMatter.SetItem(_field, matter).SetItem(_far, matter)
        };
        return new TurnResult(state, fightOn is { } hexagon ? Fight(hexagon, sides) : TurnReport.Empty);
    }
}
