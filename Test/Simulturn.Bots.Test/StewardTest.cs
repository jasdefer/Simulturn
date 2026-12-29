using Simulturn.Bots.Catalog.Search;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;
using Simulturn.Test.Common;

namespace Simulturn.Bots.Test;

public sealed class StewardTest
{
    private const string Player = LineGame.Player;
    private const string Opponent = LineGame.Opponent;

    [Test]
    public void ArmyOnAThreatenedField_StrikesTheWeakerArmyNextToIt()
    {
        GameState state = new(LineGame.Create(new Army() { Square = 12, Dot = 5 }, new Army() { Square = 2, Dot = 5 }));
        state = LineGame.After(state, (Opponent, LineGame.OpponentStart, LineGame.OpponentNext, new Army() { Square = 2 }));
        state = LineGame.After(state, (Opponent, LineGame.OpponentNext, LineGame.Center, new Army() { Square = 2 }));
        state = LineGame.After(state, (Opponent, LineGame.Center, LineGame.Next, new Army() { Square = 2 }));

        IReadOnlyDictionary<Hexagon, Command> commands = Steward.Orders(state, Player, new Strategy());

        LineGame.Destination(commands, LineGame.Start).ShouldBe(LineGame.Next);
    }

    [Test]
    public void ArmyOnAThreatenedField_DoesNotLeaveItForAStrongerArmy()
    {
        GameState state = new(LineGame.Create(new Army() { Square = 2, Dot = 5 }, new Army() { Square = 12, Dot = 5 }));
        state = LineGame.After(state, (Opponent, LineGame.OpponentStart, LineGame.OpponentNext, new Army() { Square = 12 }));
        state = LineGame.After(state, (Opponent, LineGame.OpponentNext, LineGame.Center, new Army() { Square = 12 }));
        state = LineGame.After(state, (Opponent, LineGame.Center, LineGame.Next, new Army() { Square = 12 }));

        IReadOnlyDictionary<Hexagon, Command> commands = Steward.Orders(state, Player, new Strategy());

        LineGame.Destination(commands, LineGame.Start).ShouldBeNull();
    }

    [Test]
    public void WithoutAFieldAndTheNextOneOccupied_SavesForAPlaneInsteadOfTraining()
    {
        // The matter pays for something else at once, but only a plane brings an income again.
        Army occupiers = new() { Square = 2 };
        GameState state = new(LineGame.Create(new Army() { Dot = 5 }, new Army() { Square = 2, Dot = 5 }, matter: 0, startMatter: 400, centerMatter: 10000));
        state = LineGame.After(state, (Opponent, LineGame.OpponentStart, LineGame.OpponentNext, occupiers));
        state = LineGame.After(state, (Opponent, LineGame.OpponentNext, LineGame.Center, occupiers));

        IReadOnlyDictionary<Hexagon, Command> commands = Steward.Orders(state, Player, new Strategy());

        commands.Values.ShouldAllBe(x => x.Training.IsEmpty && x.Construction.IsEmpty);
    }

    [Test]
    public void WithAGoal_SendsTheMainArmyThereWhateverTheStrategySays()
    {
        // The strategy never attacks.
        Strategy strategy = new() { AttackRatio = double.PositiveInfinity };
        GameState state = new(LineGame.Create(new Army() { Square = 3 }, new Army() { Square = 3 }));

        IReadOnlyDictionary<Hexagon, Command> alone = Steward.Orders(state, Player, strategy);
        IReadOnlyDictionary<Hexagon, Command> withGoal = Steward.Orders(state, Player, new Intent(strategy) { Goal = (LineGame.OpponentStart, 1) });

        alone.Values.SelectMany(x => x.Movements).ShouldBeEmpty();
        withGoal[LineGame.Start].Movements.ShouldBe([new MovementOrder() { Destination = LineGame.Next, Army = new Army() { Square = 3 } }]);
    }

    [Test]
    [Arguments(Unit.Triangle, Building.Pyramid)]
    [Arguments(Unit.Circle, Building.Dome)]
    [Arguments(Unit.Square, Building.Cube)]
    public void WithATypeToTrain_BuildsWhatItNeedsForIt(Unit unit, Building building)
    {
        GameState state = new(LineGame.Create(new Army() { Dot = 12 }, Army.Empty, startMatter: 1000));

        IReadOnlyDictionary<Hexagon, Command> commands = Steward.Orders(state, Player, new Intent(new Strategy()) { Training = (unit, 1) });

        commands[LineGame.Start].Construction[building].ShouldBeGreaterThan((short)0);
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public void ArmyWithAGuardInItsWay_ReachesItsGoalOnlyWithADetour(bool detours)
    {
        // From the start only the hexagon of the guard is nearer to the goal, and the army does not beat the guard.
        Hexagon start = new(2, 0);
        Hexagon goal = new(-2, 0);
        GameState state = new(TestSettings.Create(
            Maps.Disc(2)
                .SetItem(start, Maps.Start(Player, army: new Army() { Square = 3 }))
                .SetItem(new Hexagon(1, 0), new HexagonSettings() { NeutralArmy = new Army() { Triangle = 10, Circle = 10, Square = 10 } })
                .SetItem(goal, Maps.Start(Opponent, army: Army.Empty))));
        Intent intent = new(new Strategy() { Detours = detours }) { Goal = (goal, 1) };

        for (int turn = 0; turn < 5; turn++)
        {
            state = state.AfterTurn(new Dictionary<string, IReadOnlyDictionary<Hexagon, Command>>()
            {
                { Player, Steward.Orders(state, Player, intent) },
                { Opponent, new Dictionary<Hexagon, Command>() }
            });
        }

        Steward.MainArmy(state.PlayerStates[Player]).ShouldBe(detours ? goal : start);
    }

    [Test]
    public void WithoutADot_TrainsOneBeforeItSavesForAnything()
    {
        // The space is nearly used up, so an axis is wanted. Without a dot nobody could build it.
        GameState state = new(LineGame.Create(new Army() { Square = 3 }, new Army() { Dot = 5 }, startMatter: 95));

        IReadOnlyDictionary<Hexagon, Command> commands = Steward.Orders(state, Player, new Strategy());

        commands[LineGame.Start].Training.ShouldBe(new Army() { Dot = 1 });
    }

    [Test]
    public void ArmyOfAnOpponentOnTheOnlyPlane_NoDotIsTrainedForItToKill()
    {
        GameState state = new GameState(LineGame.Create(Army.Empty, new Army() { Dot = 5 }, startMatter: 1000))
            .WithPlayer(Opponent, x => x with { Armies = x.Armies.SetItem(LineGame.Start, new Army() { Square = 1 }) });

        IReadOnlyDictionary<Hexagon, Command> commands = Steward.Orders(state, Player, new Strategy());

        commands.Values.ShouldAllBe(x => x.Training.IsEmpty);
    }

    [Test]
    [MethodDataSource(typeof(MatchCases), nameof(MatchCases.MapTypes))]
    public void BothSeats_OrderTheSameOnAMapTurnedAround(MapType type)
    {
        // As long as both order the same, the state stays the same for both.
        GameState state = new(DefaultSettings.Create(MapGeneratorOptions.Of(type)));
        Strategy strategy = new() { Fields = 2 };
        for (int turn = 1; turn <= 60; turn++)
        {
            Dictionary<string, IReadOnlyDictionary<Hexagon, Command>> commands = state.PlayerIds.ToDictionary(x => x, x => Steward.Orders(state, x, strategy));

            Describe(commands[state.PlayerIds[1]], sixths: 3).ShouldBe(Describe(commands[state.PlayerIds[0]], sixths: 0), $"turn {turn}");

            state = state.AfterTurn(commands);
        }
    }

    /// <summary>
    /// The commands on the map turned by so many times 60°.
    /// </summary>
    private static string Describe(IReadOnlyDictionary<Hexagon, Command> commands, int sixths)
    {
        return string.Join(Environment.NewLine, commands
            .Where(x => !x.Value.IsEmpty)
            .OrderBy(x => x.Key.Rotate(sixths))
            .Select(x => $"{x.Key.Rotate(sixths)}: train {x.Value.Training}, construct {x.Value.Construction}, research {x.Value.Research}, move {string.Join(" and ", x.Value.Movements.Select(y => $"{y.Army} to {y.Destination.Rotate(sixths)}").Order(StringComparer.Ordinal))}"));
    }
}
