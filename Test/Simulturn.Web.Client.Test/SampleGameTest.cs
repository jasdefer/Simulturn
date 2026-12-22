using Shouldly;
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
    public void Play_ABotForTheWrongNumberOfSeats_Throws()
    {
        Should.Throw<ArgumentException>(() => SampleGame.Play(MapGeneratorOptions.Guarded, ["rules"]));
    }
}
