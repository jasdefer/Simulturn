using Simulturn.Bots.Catalog.Search;
using Simulturn.Core.Assessment;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Extensions;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;
using Simulturn.Test.Common;

namespace Simulturn.Bots.Test;

public sealed class BeliefTest
{
    private const string Player = LineGame.Player;
    private const string Opponent = LineGame.Opponent;

    /// <summary>
    /// What an opponent orders that knows everything and plays by the defaults.
    /// </summary>
    private static IReadOnlyDictionary<Hexagon, Command> Orders(GameState state, string opponent)
    {
        return Steward.Orders(state, opponent, new Strategy());
    }

    [Test]
    public void AtTheStart_IsTheTrueState()
    {
        GameState state = new(DefaultSettings.Create(MapGeneratorOptions.Guarded));
        string player = state.PlayerIds[0];
        string opponent = state.PlayerIds[1];
        PlayerGameState view = FogOfWar.GetPlayerGameState(state, player);

        GameState belief = Belief.After(null, view, Knowledge.After(null, view), Orders);

        belief.PlayerStates[opponent].Armies.ShouldBe(state.PlayerStates[opponent].Armies, ignoreOrder: true);
        belief.PlayerStates[opponent].Compounds.ShouldBe(state.PlayerStates[opponent].Compounds, ignoreOrder: true);
        belief.PlayerStates[opponent].Matter.ShouldBe(state.PlayerStates[opponent].Matter);
        belief.NeutralArmies.ShouldBe(state.NeutralArmies, ignoreOrder: true);
    }

    [Test]
    public void DotsThatMarchWithTheArmy_AreNotTakenForNewFightingUnits()
    {
        // The dots have a field to work on, so they are expected to stay there. Only the number of
        // units is seen, and the opponent has the matter for as many fighting units.
        Army all = new() { Square = 5, Dot = 12 };
        GameSettings settings = TestSettings.Create(
            Maps.Line(-2, 2)
                .SetItem(LineGame.Start, Maps.Start(Player))
                .SetItem(LineGame.Center, Maps.Start(Opponent, 10000, all)),
            startMatter: 3000);
        GameState start = new(settings);
        PlayerGameState view = FogOfWar.GetPlayerGameState(start, Player);
        Knowledge knowledge = Knowledge.After(null, view);
        GameState belief = Belief.After(null, view, knowledge, Orders);

        view = FogOfWar.GetPlayerGameState(LineGame.After(start, (Opponent, LineGame.Center, LineGame.Next, all)), Player);
        belief = Belief.After(belief, view, Knowledge.After(knowledge, view), Orders);

        belief.PlayerStates[Opponent].Armies[LineGame.Next].ShouldBe(all);
    }

    [Test]
    public void GuardThatLostUnits_HasAsManyUnitsAsAreSeen()
    {
        Army guard = new() { Triangle = 2, Circle = 2, Square = 2 };
        GameSettings settings = TestSettings.Create(
            Maps.Line(-2, 2)
                .SetItem(LineGame.Start, Maps.Start(Player))
                .SetItem(LineGame.Next, new HexagonSettings() { NeutralArmy = guard })
                .SetItem(LineGame.OpponentStart, Maps.Start(Opponent)));
        GameState start = new(settings);

        for (short units = 1; units <= guard.Total; units++)
        {
            // Only the number is seen, so the types that are left do not matter.
            GameState state = start with { NeutralArmies = start.NeutralArmies.SetItem(LineGame.Next, new Army() { Triangle = units }) };
            PlayerGameState view = FogOfWar.GetPlayerGameState(state, Player);

            GameState belief = Belief.After(null, view, Knowledge.After(null, view), Orders);

            belief.NeutralArmies[LineGame.Next].Total.ShouldBe(units);
        }
    }

    [Test]
    public void ArmyWithFewerUnitsThanImagined_KeepsItsMix()
    {
        GameSettings settings = TestSettings.Create(
            Maps.Line(-2, 2)
                .SetItem(LineGame.Start, Maps.Start(Player))
                .SetItem(LineGame.Next, Maps.Start(Opponent, 10000, new Army() { Triangle = 10, Circle = 2 })));
        GameState start = new(settings);
        PlayerState opponent = start.PlayerStates[Opponent];
        GameState state = start with
        {
            PlayerStates = start.PlayerStates.SetItem(Opponent, opponent with { Armies = opponent.Armies.SetItem(LineGame.Next, new Army() { Square = 5 }) })
        };
        PlayerGameState view = FogOfWar.GetPlayerGameState(state, Player);

        GameState belief = Belief.After(null, view, Knowledge.After(null, view), Orders);

        belief.PlayerStates[Opponent].Armies[LineGame.Next].ShouldBe(new Army() { Triangle = 4, Circle = 1 });
    }

    [Test]
    [Arguments(true, 3)]
    [Arguments(false, 0)]
    public void UnitsThatWonAFightButCannotHaveBeenPaid_StayOnlyWhereFightsAreTrusted(bool trustsFights, int expected)
    {
        // The opponent never had the matter for the squares. The player loses its last unit to them and sees nothing after that.
        Army squares = new() { Square = 3 };
        GameState start = new(LineGame.Create(new Army() { Dot = 1 }, new Army() { Dot = 5 }, matter: 0));
        PlayerGameState view = FogOfWar.GetPlayerGameState(start, Player);
        Knowledge knowledge = Knowledge.After(null, view);
        GameState belief = Belief.After(null, view, knowledge, Orders, trustsFights);
        GameState state = start.WithPlayer(Opponent, x => x with { Armies = x.Armies.SetItem(LineGame.Next, squares) });

        foreach (Hexagon destination in (Hexagon[])[LineGame.Start, LineGame.Next])
        {
            Hexagon origin = destination == LineGame.Start ? LineGame.Next : LineGame.Start;
            TurnResult turn = TurnResolution.Resolve(state, new Dictionary<string, IReadOnlyDictionary<Hexagon, Command>>()
            {
                { Player, new Dictionary<Hexagon, Command>() },
                { Opponent, new Dictionary<Hexagon, Command>() { { origin, new Command() { Movements = [new MovementOrder() { Destination = destination, Army = squares }] } } } }
            });
            state = turn.State;
            view = FogOfWar.GetPlayerGameState(turn, Player);
            knowledge = Knowledge.After(knowledge, view);
            belief = Belief.After(belief, view, knowledge, Orders, trustsFights);
        }

        belief.PlayerStates[Opponent].Armies.Values.Sum().Square.ShouldBe((short)expected);
    }
}
