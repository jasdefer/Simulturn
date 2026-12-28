using Shouldly;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;
using Simulturn.Web.Client.Sample;

namespace Simulturn.Web.Client.Test;

public sealed class SampleGameTest
{
    private static readonly SampleGame _game = SampleGame.Play(MapGeneratorOptions.Guarded, ["rules", "random"]);

    [Test]
    public void Play_KeepsEveryTurnFromTheStartToTheEnd()
    {
        _game.Turns.Select(turn => (int)turn.State.Turn).ShouldBe(Enumerable.Range(0, _game.Result.Turns + 1));
        _game.LastTurn.ShouldBe(_game.Result.Turns);
    }

    [Test]
    public void Play_KeepsTheReportOfEveryTurn()
    {
        _game.Turns[0].Report.Activities.ShouldBeEmpty();
        _game.Turns.Skip(1).ShouldAllBe(turn => !turn.Report.Activities.IsEmpty);
    }

    [Test]
    public void View_IsTheCutOfThePlayerOfThatTurn()
    {
        PlayerGameState view = _game.View(_game.LastTurn, "Player01");

        view.PlayerId.ShouldBe("Player01");
        view.Turn.ShouldBe(_game.Turns[^1].State.Turn);
    }

    [Test]
    public void Commands_LeadToTheNextTurn()
    {
        for (int turn = 0; turn < _game.LastTurn; turn++)
        {
            GameState state = _game.Turns[turn].State;
            TurnResult resolved = TurnResolution.Resolve(state, state.PlayerIds.ToDictionary(playerId => playerId, playerId => _game.Commands(turn, playerId)));

            GameState next = _game.Turns[turn + 1].State;
            foreach (string playerId in state.PlayerIds)
            {
                resolved.State.PlayerStates[playerId].Matter.ShouldBe(next.PlayerStates[playerId].Matter, $"turn {turn}");
                resolved.State.PlayerStates[playerId].UsedSpace.ShouldBe(next.PlayerStates[playerId].UsedSpace, $"turn {turn}");
                resolved.State.PlayerStates[playerId].Armies.ShouldBe(next.PlayerStates[playerId].Armies, ignoreOrder: true, $"turn {turn}");
            }
        }
    }

    [Test]
    public void Commands_OfTheLastTurn_AreEmpty()
    {
        _game.Commands(_game.LastTurn, "Player01").ShouldBeEmpty();
    }

    [Test]
    public void Play_ABotForTheWrongNumberOfSeats_Throws()
    {
        Should.Throw<ArgumentException>(() => SampleGame.Play(MapGeneratorOptions.Guarded, ["rules"]));
    }
}
