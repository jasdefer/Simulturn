using System.Collections.Immutable;
using Shouldly;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;
using Simulturn.Test.Common;
using Simulturn.Web.Client.Sheets;

namespace Simulturn.Web.Client.Test;

public sealed class FieldHarvestTest
{
    private const string Player = "Player01";
    private const string Opponent = "Player02";

    private static readonly Hexagon _home = new(0, 0);
    private static readonly Hexagon _free = new(1, 0);
    private static readonly Hexagon _opponentHome = new(2, 0);

    [Test]
    public void Of_AFieldWithAPlane_CountsTheDotsAndTellsTheLimit()
    {
        HarvestOf(Sheet(dots: 5), _home).ShouldBe(new FieldHarvest(5, 12));
    }

    [Test]
    public void Of_MoreDotsThanTheLimit_StaysAtTheLimit()
    {
        HarvestOf(Sheet(dots: 15), _home).ShouldBe(new FieldHarvest(12, 12));
    }

    [Test]
    public void Of_AFieldWithoutADot_TellsTheLimit()
    {
        HarvestOf(Sheet(dots: 0), _home).ShouldBe(new FieldHarvest(0, 12));
    }

    [Test]
    [Arguments(5, 4)]
    [Arguments(12, 11)]
    [Arguments(13, 12)]
    public void Of_WithABuildingOrdered_MissesTheDotOnlyIfNoOtherTakesItsPlace(int dots, int harvesters)
    {
        PlayerSheet sheet = Ordered(Sheet(dots), new CommandsBuilder().Construct(_home, Compound.FromBuilding(Building.Axis, 1)));

        HarvestOf(sheet, _home).ShouldBe(new FieldHarvest(harvesters, 12));
    }

    [Test]
    public void Of_WithADotOrdered_DoesNotCountItYet()
    {
        PlayerSheet sheet = Ordered(Sheet(dots: 5), new CommandsBuilder().Train(_home, Army.FromUnit(Unit.Dot, 1)));

        HarvestOf(sheet, _home).ShouldBe(new FieldHarvest(5, 12));
    }

    [Test]
    public void Of_WithDotsSentAway_StillCountsThem()
    {
        PlayerSheet sheet = Ordered(Sheet(dots: 5), new CommandsBuilder().Move(_home, _free, Army.FromUnit(Unit.Dot, 2)));

        HarvestOf(sheet, _home).ShouldBe(new FieldHarvest(5, 12));
    }

    [Test]
    public void Of_AFieldWithoutAPlaneOfYours_IsNothing()
    {
        PlayerSheet sheet = Last(State(dots: 5).WithPlayer(Player, player => player with { Armies = player.Armies.Add(_free, new Army() { Dot = 3 }) }));

        sheet.Knowledge.Matter(_free).Value.ShouldBeGreaterThan(0);
        HarvestOf(sheet, _free).ShouldBeNull();
    }

    [Test]
    public void Of_TheFieldOfAnOpponent_IsNeverKnown()
    {
        PlayerSheet sheet = Sheet(dots: 5);

        FieldOwner opponent = KnownField.Of(sheet, _opponentHome).Owners.ShouldHaveSingleItem();

        opponent.Buildings.Plane.ShouldBe((short)1);
        opponent.Harvest.ShouldBeNull();
    }

    [Test]
    public void Of_AFullState_TellsTheHarvestOfEveryPlayer()
    {
        GameState state = State(dots: 7);

        KnownField.Of(state, _home).Owners.ShouldHaveSingleItem().Harvest.ShouldBe(new FieldHarvest(7, 12));
        KnownField.Of(state, _opponentHome).Owners.ShouldHaveSingleItem().Harvest.ShouldBe(new FieldHarvest(5, 12));
    }

    [Test]
    public void Of_AFieldWithoutMatterLeft_IsNothing()
    {
        GameState state = State(dots: 5);

        HarvestOf(Last(state with { RemainingMatter = state.RemainingMatter.SetItem(_home, 0) }), _home).ShouldBeNull();
    }

    [Test]
    public void Of_OnceTheGameIsOver_TellsTheSame()
    {
        PlayerSheet sheet = Sheet(dots: 5);
        PlayerSheet won = sheet with { View = sheet.View with { Standing = sheet.View.Standing with { Outcome = new Victory(Player) } } };

        HarvestOf(won, _home).ShouldBe(new FieldHarvest(5, 12));
    }

    private static FieldHarvest? HarvestOf(PlayerSheet sheet, Hexagon hexagon)
    {
        return KnownField.Of(sheet, hexagon).Owners.Single(owner => owner.PlayerId == Player).Harvest;
    }

    private static PlayerSheet Ordered(PlayerSheet sheet, CommandsBuilder commands) => sheet with { Commands = commands.ToImmutable() };

    private static PlayerSheet Sheet(int dots) => Last(State(dots));

    private static PlayerSheet Last(GameState state) => TestSheets.Last(Player, state);

    private static GameState State(int dots)
    {
        GameState state = new(DefaultSettings.Create(Maps.Line(0, 2, matter: 1000)
            .SetItem(_home, Maps.Start(Player))
            .SetItem(_opponentHome, Maps.Start(Opponent))));
        return state.WithPlayer(Player, player => player with
        {
            Armies = dots == 0 ? player.Armies.Remove(_home) : player.Armies.SetItem(_home, new Army() { Dot = (short)dots })
        });
    }
}
