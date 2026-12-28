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

public sealed class FieldHistoryTest
{
    private const string Player = "Player01";
    private const string Opponent = "Player02";

    private static readonly Hexagon _field = new(1, 0);

    // Too far from the start of the player to be seen from there.
    private static readonly Hexagon _far = new(9, 0);

    private static readonly GameState _start = new(DefaultSettings.Create(Maps.Line(0, 10, matter: 1000)
        .SetItem(new Hexagon(0, 0), Maps.Start(Player))
        .SetItem(new Hexagon(10, 0), Maps.Start(Opponent))));

    private static readonly ImmutableArray<PlayerSheet> _sheets = TestSheets.Of(
        Player,
        Turn(0, matter: 1000),
        Turn(1, matter: 1000),
        Turn(2, matter: 500, _field, Player, Opponent),
        Turn(3, matter: 0),
        Turn(4, matter: 0, _field, Player, Opponent),
        Turn(5, matter: 0, _far, Opponent, Neutral.Id));

    [Test]
    public void Fights_CarryTheTurnWhoseSheetShowsThemFirstTheLastOneFirst()
    {
        History(_sheets[..2], _field).Fights.ShouldBeEmpty();
        History(_sheets[..3], _field).Fights.Select(fight => fight.Turn).ShouldBe([2]);
        History(_sheets, _field).Fights.Select(fight => fight.Turn).ShouldBe([4, 2]);
    }

    [Test]
    public void Fights_OnAnotherField_AreNotShown()
    {
        History(_sheets, new Hexagon(0, 0)).Fights.ShouldBeEmpty();
    }

    [Test]
    public void Fights_ThePlayerTookNoPartIn_AreNotShown()
    {
        History(_sheets, _far).Fights.ShouldBeEmpty();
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
        return FieldHistory.Of(sheets, PlayerLabels.SeenBy(_start.GameSettings, Player), hexagon);
    }

    private static TurnResult Turn(ushort turn, int matter, Hexagon? fightOn = null, params string[] sides)
    {
        GameState state = _start with
        {
            Turn = turn,
            RemainingMatter = _start.RemainingMatter.SetItem(_field, matter).SetItem(_far, matter)
        };
        if (fightOn is not { } hexagon)
        {
            return new TurnResult(state, TurnReport.Empty);
        }

        ImmutableDictionary<string, Army> armies = sides.ToImmutableDictionary(side => side, _ => new Army() { Square = 1 });
        FightReport fight = new()
        {
            Armies = armies,
            Losses = armies,
            UpgradeLevels = sides.ToImmutableDictionary(side => side, _ => ImmutableDictionary<Upgrade, byte>.Empty)
        };
        return new TurnResult(state, TurnReport.Empty with { Fights = TurnReport.Empty.Fights.Add(hexagon, fight) });
    }
}
