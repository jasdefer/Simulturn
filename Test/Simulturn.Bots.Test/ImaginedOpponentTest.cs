using Simulturn.Bots.Catalog.Search;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Test.Common;

namespace Simulturn.Bots.Test;

public sealed class ImaginedOpponentTest
{
    private static readonly Strategy _strategy = new();

    [Test]
    public void TypesItHasNotSeen_ChangeNothingForTheOpponent()
    {
        GameState start = new(LineGame.Create(new Army() { Dot = 5 }, new Army() { Dot = 5 }));
        List<Unit> imagined = [];
        List<Unit> allKnowing = [];

        foreach (Unit unit in (Unit[])[Unit.Triangle, Unit.Circle, Unit.Square])
        {
            // The army stands where no unit of the opponent looks.
            GameState state = start.WithPlayer(LineGame.Player, x => x with { Armies = x.Armies.SetItem(LineGame.Next, Army.FromUnit(unit, 6)) });
            ImaginedOpponent opponent = new(LineGame.Opponent, _strategy, horizon: 2);
            opponent.See(state, PlayerTurnReport.Empty);
            imagined.Add(opponent.Intent.Training!.Value.Unit);
            allKnowing.Add(Steward.TypeToTrain(state, LineGame.Opponent, _strategy));
        }

        imagined.Distinct().Count().ShouldBe(1);
        allKnowing.Distinct().Count().ShouldBe(3);
    }

    [Test]
    public void DefeatedOpponent_OrdersNothing()
    {
        GameState state = new GameState(LineGame.Create(new Army() { Dot = 5 }, new Army() { Dot = 5 }))
            .WithPlayer(LineGame.Opponent, x => x with { Compounds = ImmutableDictionary<Hexagon, Compound>.Empty });
        ImaginedOpponent opponent = new(LineGame.Opponent, _strategy, horizon: 2);

        opponent.See(state, PlayerTurnReport.Empty);

        opponent.Orders().ShouldBeEmpty();
        opponent.Intent.IsPlain.ShouldBeTrue();
    }
}
