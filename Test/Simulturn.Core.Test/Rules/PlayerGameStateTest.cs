using System.Collections.Frozen;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Rules.Model.State.Validation;
using Simulturn.Core.Setup;
using Simulturn.Test.Common;
using System.Collections.Immutable;

namespace Simulturn.Core.Test.Rules;

public sealed class PlayerGameStateTest
{
    private static readonly Hexagon _player1Start = new Hexagon(-3, 0);
    private static readonly Hexagon _player2Start = new Hexagon(3, 0);
    private static readonly Dictionary<string, Dictionary<Hexagon, Command>> _noCommands = [];

    /// <summary>
    /// A map of 7 hexagons in a line from (-3,0) to (3,0), each holding 1000 matter.
    /// The players start on the opposite ends, 6 hexagons apart, with 5 dots and a plane each.
    /// With a visibility range of 1 and a partial visibility range of 2, the players cannot see each other initially.
    /// </summary>
    private static readonly GameSettings _gameSettings = TestSettings.Create(Maps.Line(-3, 3, matter: 1000)
        .SetItem(_player1Start, Maps.Start("Player01"))
        .SetItem(_player2Start, Maps.Start("Player02")));

    private static Dictionary<string, Dictionary<Hexagon, Command>> Move(string playerId, Hexagon from, Hexagon to, Army army)
    {
        return TestCommands.MovementsToDictionary([(playerId, from, to, army)]);
    }

    /// <summary>
    /// Places the second player on the given hexagon instead of its default start.
    /// </summary>
    private static GameSettings WithPlayer2At(Hexagon hexagon)
    {
        var hexagonSettings = _gameSettings.HexagonSettings.ToDictionary();
        hexagonSettings[_player2Start] = hexagonSettings[_player2Start] with { PlayerInitialization = null };
        hexagonSettings[hexagon] = hexagonSettings[hexagon] with
        {
            PlayerInitialization = ("Player02", new Army() { Dot = 5 }, new Compound() { Plane = 1 })
        };
        return _gameSettings with { HexagonSettings = hexagonSettings.ToFrozenDictionary() };
    }

    [Test]
    public void InitialView_ContainsOwnSurroundingsAndHidesDistantHexagons()
    {
        var gameState = new GameState(_gameSettings);
        var view = FogOfWar.GetPlayerGameState(gameState, "Player01");

        view.PlayerId.ShouldBe("Player01");
        view.Turn.ShouldBe((ushort)0);
        view.Standing.IsGameOver.ShouldBeFalse();
        view.Standing.DefeatedPlayerIds.ShouldBeEmpty();
        view.PlayerIds.ShouldBe(["Player01", "Player02"], ignoreOrder: true);
        view.PlayerState.Matter.ShouldBe(500);
        view.Observations.Count.ShouldBe(7);

        // Own start hexagon is occupied and fully known.
        view.Observations[_player1Start].Visibility.ShouldBe(Visibility.Occupied);
        view.Observations[_player1Start].RemainingMatter.ShouldBe(1000);

        // The adjacent hexagon is visible, the one behind partially visible.
        view.Observations[new Hexagon(-2, 0)].Visibility.ShouldBe(Visibility.Visible);
        view.Observations[new Hexagon(-1, 0)].Visibility.ShouldBe(Visibility.PartiallyVisible);
        view.Observations[new Hexagon(-1, 0)].RemainingMatter.ShouldBe(1000);

        // The opponent start hexagon is out of sight: no matter, no buildings, no units.
        var enemyStart = view.Observations[_player2Start];
        enemyStart.Visibility.ShouldBe(Visibility.Mapped);
        enemyStart.RemainingMatter.ShouldBeNull();
        enemyStart.OpponentCompounds.ShouldBeEmpty();
        enemyStart.OpponentUnitCounts.ShouldBeEmpty();

        // No opponent information leaks anywhere on the map.
        view.Observations.Values.ShouldAllBe(x => x.OpponentCompounds.IsEmpty && x.OpponentUnitCounts.IsEmpty);
    }

    [Test]
    public void VisibilityAt_FallsWithTheDistance()
    {
        // A visibility range of 1 and a partial visibility range of 2.
        FogOfWar.VisibilityAt(_gameSettings, 0).ShouldBe(Visibility.Occupied);
        FogOfWar.VisibilityAt(_gameSettings, 1).ShouldBe(Visibility.Visible);
        FogOfWar.VisibilityAt(_gameSettings, 2).ShouldBe(Visibility.PartiallyVisible);
        FogOfWar.VisibilityAt(_gameSettings, 3).ShouldBe(Visibility.Mapped);
    }

    [Test]
    [Arguments(Visibility.Mapped, false, false)]
    [Arguments(Visibility.PartiallyVisible, true, false)]
    [Arguments(Visibility.Visible, true, true)]
    [Arguments(Visibility.Occupied, true, true)]
    public void Sees_TheUnitsNeedMoreVisibilityThanTheBuildings(Visibility visibility, bool buildings, bool units)
    {
        FogOfWar.SeesBuildings(visibility).ShouldBe(buildings);
        FogOfWar.SeesUnits(visibility).ShouldBe(units);
    }

    [Test]
    public void Sees_OfAView_FollowsFromTheVisibilityOfTheHexagon()
    {
        var view = FogOfWar.GetPlayerGameState(new GameState(_gameSettings), "Player01");

        // Next to the start, and one hexagon further.
        FogOfWar.SeesUnits(view, new Hexagon(-2, 0)).ShouldBeTrue();
        FogOfWar.SeesUnits(view, new Hexagon(-1, 0)).ShouldBeFalse();
        FogOfWar.SeesBuildings(view, new Hexagon(-1, 0)).ShouldBeTrue();
        FogOfWar.SeesBuildings(view, _player2Start).ShouldBeFalse();
    }

    [Test]
    public void PartialVisibility_RevealsBuildingsAndMatterButNoUnits()
    {
        var gameSettings = WithPlayer2At(new Hexagon(-1, 0));
        var gameState = new GameState(gameSettings);
        var view = FogOfWar.GetPlayerGameState(gameState, "Player01");

        var observation = view.Observations[new Hexagon(-1, 0)];
        observation.Visibility.ShouldBe(Visibility.PartiallyVisible);
        observation.RemainingMatter.ShouldBe(1000);
        observation.OpponentCompounds.ShouldHaveSingleItem();
        observation.OpponentCompounds["Player02"].ShouldBe(new Compound() { Plane = 1 });
        observation.OpponentUnitCounts.ShouldBeEmpty();
    }

    [Test]
    public void FullVisibility_RevealsUnitCount()
    {
        var gameSettings = WithPlayer2At(new Hexagon(-2, 0));
        var gameState = new GameState(gameSettings);
        var view = FogOfWar.GetPlayerGameState(gameState, "Player01");

        var observation = view.Observations[new Hexagon(-2, 0)];
        observation.Visibility.ShouldBe(Visibility.Visible);
        observation.OpponentCompounds["Player02"].ShouldBe(new Compound() { Plane = 1 });
        observation.OpponentUnitCounts.ShouldHaveSingleItem();
        observation.OpponentUnitCounts["Player02"].ShouldBe(5);
    }

    [Test]
    public void VisibleHexagon_ShowsTheRemainingMatterOfTheTurn()
    {
        var gameState = new GameState(_gameSettings);
        var turn1 = gameState.AfterTurn(_noCommands);
        var view = FogOfWar.GetPlayerGameState(turn1, "Player01");

        // 5 dots harvested 50 matter on the own hexagon.
        view.Observations[_player1Start].RemainingMatter.ShouldBe(1000 - 50);
    }

    [Test]
    public void Scouting_ViewShowsOnlyWhatIsInSightThisTurn()
    {
        var gameState = new GameState(_gameSettings);
        var scout = new Army() { Dot = 1 };

        // Move a single dot from (-3,0) towards the opponent, one hexagon per turn.
        var turn1 = gameState.AfterTurn(Move("Player01", new Hexagon(-3, 0), new Hexagon(-2, 0), scout));
        var turn2 = turn1.AfterTurn(Move("Player01", new Hexagon(-2, 0), new Hexagon(-1, 0), scout));
        var turn3 = turn2.AfterTurn(Move("Player01", new Hexagon(-1, 0), new Hexagon(0, 0), scout));
        var turn4 = turn3.AfterTurn(Move("Player01", new Hexagon(0, 0), new Hexagon(1, 0), scout));

        // From (1,0) the opponent start hexagon is partially visible: buildings and matter, but no units.
        var view = FogOfWar.GetPlayerGameState(turn4, "Player01");
        var observation = view.Observations[_player2Start];
        observation.Visibility.ShouldBe(Visibility.PartiallyVisible);
        observation.RemainingMatter.ShouldBe(1000 - 4 * 50); // 5 dots harvested 50 matter per turn
        observation.OpponentCompounds["Player02"].ShouldBe(new Compound() { Plane = 1 });
        observation.OpponentUnitCounts.ShouldBeEmpty();

        // Retreat: the opponent start hexagon is out of sight again, the view shows nothing of it.
        var turn5 = turn4.AfterTurn(Move("Player01", new Hexagon(1, 0), new Hexagon(0, 0), scout));
        view = FogOfWar.GetPlayerGameState(turn5, "Player01");
        observation = view.Observations[_player2Start];
        observation.Visibility.ShouldBe(Visibility.Mapped);
        observation.RemainingMatter.ShouldBeNull();
        observation.OpponentCompounds.ShouldBeEmpty();
        observation.OpponentUnitCounts.ShouldBeEmpty();

        // Scout again and move next to the opponent: full visibility reveals the unit count.
        var turn6 = turn5.AfterTurn(Move("Player01", new Hexagon(0, 0), new Hexagon(1, 0), scout));
        var turn7 = turn6.AfterTurn(Move("Player01", new Hexagon(1, 0), new Hexagon(2, 0), scout));
        view = FogOfWar.GetPlayerGameState(turn7, "Player01");
        observation = view.Observations[_player2Start];
        observation.Visibility.ShouldBe(Visibility.Visible);
        observation.OpponentUnitCounts["Player02"].ShouldBe(5);
    }

    [Test]
    public void GetPlayerGameState_ThrowsForUnknownPlayer()
    {
        var gameState = new GameState(_gameSettings);

        Should.Throw<ArgumentException>(() => FogOfWar.GetPlayerGameState(gameState, "UnknownPlayer"));
    }

    [Test]
    public void ValidateWithView_AcceptsValidCommands()
    {
        var gameState = new GameState(_gameSettings);
        var view = FogOfWar.GetPlayerGameState(gameState, "Player01");
        var commands = Move("Player01", _player1Start, new Hexagon(-2, 0), new Army() { Dot = 2 });

        CommandValidator.Validate(view, commands["Player01"]).ShouldBeEmpty();
    }

    [Test]
    public void ValidateWithView_ReportsTheSameViolationsAsWithTheGameState()
    {
        var gameState = new GameState(_gameSettings);
        var view = FogOfWar.GetPlayerGameState(gameState, "Player01");
        var commands = Move("Player01", _player1Start, new Hexagon(-2, 0), new Army() { Dot = 10 });

        var withView = CommandValidator.Validate(view, commands["Player01"]).Select(x => x.Value).ToList();
        var withState = CommandValidator.Validate(gameState, "Player01", commands["Player01"]).Select(x => x.Value).ToList();

        withView.ShouldHaveSingleItem().ShouldBe(new MissingArmyForMovement("Player01", _player1Start, Unit.Dot, 10, 5));
        withView.ShouldBe(withState);
    }
}
