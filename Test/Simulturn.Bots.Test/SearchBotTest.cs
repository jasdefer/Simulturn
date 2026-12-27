using Simulturn.Bots.Catalog;
using Simulturn.Bots.Catalog.Rules;
using Simulturn.Bots.Catalog.Search;
using Simulturn.Core.Assessment;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Extensions;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;
using Simulturn.Test.Common;

namespace Simulturn.Bots.Test;

public sealed class SearchBotTest
{
    private const string Player = BotGame.Player;
    private const string Opponent = BotGame.Opponent;
    private static readonly Hexagon _start = new(-2, 0);
    private static readonly Hexagon _next = new(-1, 0);
    private static readonly Hexagon _center = new(0, 0);
    private static readonly Hexagon _opponentStart = new(2, 0);

    /// <summary>
    /// A map of 5 hexagons in a line, the players on its ends.
    /// </summary>
    private static GameSettings CreateSettings(Army army, Army opponentArmy, int matter = 10000, int startMatter = 0, int centerMatter = 0)
    {
        return TestSettings.Create(
            Maps.Line(-2, 2)
                .SetItem(_start, Maps.Start(Player, matter, army))
                .SetItem(_center, Maps.Hexagon(centerMatter))
                .SetItem(_opponentStart, Maps.Start(Opponent, matter, opponentArmy)),
            startMatter);
    }

    private static GameState After(GameState state, params (string PlayerId, Hexagon Origin, Hexagon Destination, Army Army)[] movements)
    {
        return state.AfterTurn(movements
            .GroupBy(x => x.PlayerId)
            .ToDictionary(x => x.Key, x => (IReadOnlyDictionary<Hexagon, Command>)x.ToDictionary(
                y => y.Origin,
                y => new Command() { Movements = [new MovementOrder() { Destination = y.Destination, Army = y.Army }] })));
    }

    private static Hexagon? Destination(IReadOnlyDictionary<Hexagon, Command> commands, Hexagon origin)
    {
        return commands.TryGetValue(origin, out Command? command)
            ? command.Movements.Where(x => x.Army.Total > x.Army.Dot).Select(x => (Hexagon?)x.Destination).SingleOrDefault()
            : null;
    }

    [Test]
    public void Belief_AtTheStart_IsTheTrueState()
    {
        GameState state = new(DefaultSettings.Create(MapGeneratorOptions.Guarded));
        string player = state.PlayerIds[0];
        string opponent = state.PlayerIds[1];
        PlayerGameState view = FogOfWar.GetPlayerGameState(state, player);

        GameState belief = Belief.After(null, view, Knowledge.After(null, view), new Strategy());

        belief.PlayerStates[opponent].Armies.ShouldBe(state.PlayerStates[opponent].Armies, ignoreOrder: true);
        belief.PlayerStates[opponent].Compounds.ShouldBe(state.PlayerStates[opponent].Compounds, ignoreOrder: true);
        belief.PlayerStates[opponent].Matter.ShouldBe(state.PlayerStates[opponent].Matter);
        belief.NeutralArmies.ShouldBe(state.NeutralArmies, ignoreOrder: true);
    }

    [Test]
    public void Belief_DotsThatMarchWithTheArmy_AreNotTakenForNewFightingUnits()
    {
        // The dots have a field to work on, so they are expected to stay there. Only the number of
        // units is seen, and the opponent has the matter for as many fighting units.
        Army all = new() { Square = 5, Dot = 12 };
        GameSettings settings = TestSettings.Create(
            Maps.Line(-2, 2)
                .SetItem(_start, Maps.Start(Player))
                .SetItem(_center, Maps.Start(Opponent, 10000, all)),
            startMatter: 3000);
        GameState start = new(settings);
        PlayerGameState view = FogOfWar.GetPlayerGameState(start, Player);
        Knowledge knowledge = Knowledge.After(null, view);
        GameState belief = Belief.After(null, view, knowledge, new Strategy());

        view = FogOfWar.GetPlayerGameState(After(start, (Opponent, _center, _next, all)), Player);
        belief = Belief.After(belief, view, Knowledge.After(knowledge, view), new Strategy());

        belief.PlayerStates[Opponent].Armies[_next].ShouldBe(all);
    }

    [Test]
    public void Belief_GuardThatLostUnits_HasAsManyUnitsAsAreSeen()
    {
        Army guard = new() { Triangle = 2, Circle = 2, Square = 2 };
        GameSettings settings = TestSettings.Create(
            Maps.Line(-2, 2)
                .SetItem(_start, Maps.Start(Player))
                .SetItem(_next, new HexagonSettings() { NeutralArmy = guard })
                .SetItem(_opponentStart, Maps.Start(Opponent)));
        GameState start = new(settings);

        for (short units = 1; units <= guard.Total; units++)
        {
            // Only the number is seen, so the types that are left do not matter.
            GameState state = start with { NeutralArmies = start.NeutralArmies.SetItem(_next, new Army() { Triangle = units }) };
            PlayerGameState view = FogOfWar.GetPlayerGameState(state, Player);

            GameState belief = Belief.After(null, view, Knowledge.After(null, view), new Strategy());

            belief.NeutralArmies[_next].Total.ShouldBe(units);
        }
    }

    [Test]
    public void Belief_ArmyWithFewerUnitsThanImagined_KeepsItsMix()
    {
        GameSettings settings = TestSettings.Create(
            Maps.Line(-2, 2)
                .SetItem(_start, Maps.Start(Player))
                .SetItem(_next, Maps.Start(Opponent, 10000, new Army() { Triangle = 10, Circle = 2 })));
        GameState start = new(settings);
        PlayerState opponent = start.PlayerStates[Opponent];
        GameState state = start with
        {
            PlayerStates = start.PlayerStates.SetItem(Opponent, opponent with { Armies = opponent.Armies.SetItem(_next, new Army() { Square = 5 }) })
        };
        PlayerGameState view = FogOfWar.GetPlayerGameState(state, Player);

        GameState belief = Belief.After(null, view, Knowledge.After(null, view), new Strategy());

        belief.PlayerStates[Opponent].Armies[_next].ShouldBe(new Army() { Triangle = 4, Circle = 1 });
    }

    [Test]
    public void Rollout_VictoryNow_IsWorthMoreThanTheSameVictoryLater()
    {
        // The same army razes the undefended base from three, two and one hexagon away.
        GameSettings settings = CreateSettings(new Army() { Square = 12 }, Army.Empty, matter: 0);
        GameState near = new(settings);
        near = After(near, (Player, _start, _next, new Army() { Square = 12 }));
        GameState nearer = After(near, (Player, _next, _center, new Army() { Square = 12 }));
        GameState nearest = After(nearer, (Player, _center, new Hexagon(1, 0), new Army() { Square = 12 }));
        Strategy strategy = new();

        double[] values = [.. new[] { near, nearer, nearest }.Select(x => Rollout.Play(x, Player, strategy, strategy, turns: 15))];

        values[0].ShouldBeGreaterThan(1);
        values[1].ShouldBeGreaterThan(values[0]);
        values[2].ShouldBeGreaterThan(values[1]);
    }

    [Test]
    public void Steward_ArmyOnAThreatenedField_StrikesTheWeakerArmyNextToIt()
    {
        GameState state = new(CreateSettings(new Army() { Square = 12, Dot = 5 }, new Army() { Square = 2, Dot = 5 }));
        state = After(state, (Opponent, _opponentStart, new Hexagon(1, 0), new Army() { Square = 2 }));
        state = After(state, (Opponent, new Hexagon(1, 0), _center, new Army() { Square = 2 }));
        state = After(state, (Opponent, _center, _next, new Army() { Square = 2 }));

        IReadOnlyDictionary<Hexagon, Command> commands = Steward.Orders(state, Player, new Strategy());

        Destination(commands, _start).ShouldBe(_next);
    }

    [Test]
    public void Steward_ArmyOnAThreatenedField_DoesNotLeaveItForAStrongerArmy()
    {
        GameState state = new(CreateSettings(new Army() { Square = 2, Dot = 5 }, new Army() { Square = 12, Dot = 5 }));
        state = After(state, (Opponent, _opponentStart, new Hexagon(1, 0), new Army() { Square = 12 }));
        state = After(state, (Opponent, new Hexagon(1, 0), _center, new Army() { Square = 12 }));
        state = After(state, (Opponent, _center, _next, new Army() { Square = 12 }));

        IReadOnlyDictionary<Hexagon, Command> commands = Steward.Orders(state, Player, new Strategy());

        Destination(commands, _start).ShouldBeNull();
    }

    [Test]
    public void Steward_WithoutAFieldAndTheNextOneOccupied_SavesForAPlaneInsteadOfTraining()
    {
        // The matter pays for something else at once, but only a plane brings an income again.
        Army occupiers = new() { Square = 2 };
        GameState state = new(CreateSettings(new Army() { Dot = 5 }, new Army() { Square = 2, Dot = 5 }, matter: 0, startMatter: 400, centerMatter: 10000));
        state = After(state, (Opponent, _opponentStart, new Hexagon(1, 0), occupiers));
        state = After(state, (Opponent, new Hexagon(1, 0), _center, occupiers));

        IReadOnlyDictionary<Hexagon, Command> commands = Steward.Orders(state, Player, new Strategy());

        commands.Values.ShouldAllBe(x => x.Training.IsEmpty && x.Construction.IsEmpty);
    }

    [Test]
    public void ArmyThatWinsClearly_RazesTheOpponent()
    {
        GameSettings settings = CreateSettings(new Army() { Square = 12, Dot = 5 }, new Army() { Dot = 5 }, matter: 0);

        var (states, _) = BotGame.Play(settings, new SearchBot(), turns: 12);

        states[^1].PlayerStates[Opponent].Compounds.Values.ShouldAllBe(x => x.IsEmpty);
    }

    [Test]
    public void MatchAgainstAnOpponentThatDoesNothing_IsWonAlthoughDotsAreImaginedThatDoNotExist()
    {
        // The bot expects the opponent to train dots, and here it once chased them for the whole game.
        GameSettings settings = DefaultSettings.Create(MapGeneratorOptions.Expansions with { Seed = 2 });
        ImmutableArray<string> seats = settings.PlayerIds;

        MatchResult result = Match.Play(
            settings,
            new Dictionary<string, IBot>() { { seats[0], new SearchBot() }, { seats[1], new IdleBot() } },
            new MatchLimits() { MaxTurns = 100 });

        result.WinnerId.ShouldBe(seats[0]);
    }

    [Test]
    public void SameSettings_PlayTheSameMatch()
    {
        GameSettings settings = DefaultSettings.Create(MapGeneratorOptions.Expansions);
        MatchLimits limits = new() { MaxTurns = 40 };
        List<string> Played()
        {
            List<string> states = [];
            Match.Play(settings, new Dictionary<string, IBot>() { { Player, new SearchBot() }, { Opponent, new RuleBot(1) } }, limits, x => states.Add(GameStateSnapshot.Of(x.State)));
            return states;
        }

        Played().ShouldBe(Played());
    }
}
