using System.Collections.Immutable;
using Shouldly;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;
using Simulturn.Test.Common;
using Simulturn.Web.Client.Sample;
using Simulturn.Web.Client.Sheets;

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
    public void Sheets_AreTheGameOfOnePlayerTurnByTurn()
    {
        ImmutableArray<PlayerSheet> sheets = _game.Sheets("Player02");

        sheets.Select(sheet => (int)sheet.View.Turn).ShouldBe(Enumerable.Range(0, _game.Turns.Length));
        sheets.ShouldAllBe(sheet => sheet.View.PlayerId == "Player02");
    }

    [Test]
    public void Sheets_HoldTheCommandsThatLedToTheNextTurn()
    {
        Dictionary<string, ImmutableArray<PlayerSheet>> sheets = _game.Turns[0].State.PlayerIds.ToDictionary(playerId => playerId, _game.Sheets);

        for (int turn = 0; turn < _game.LastTurn; turn++)
        {
            GameState resolved = TurnResolution.Resolve(_game.Turns[turn].State, sheets.ToDictionary(player => player.Key, player => player.Value[turn].Commands)).State;

            GameStateSnapshot.Of(resolved).ShouldBe(GameStateSnapshot.Of(_game.Turns[turn + 1].State), $"turn {turn}");
        }
    }

    [Test]
    public void Sheets_TheLastOne_HasNoCommands()
    {
        _game.Sheets("Player01")[^1].Commands.ShouldBeEmpty();
    }

    [Test]
    public void SheetsAt_EndWithTheOpenTurnAndNoOrdersOnIt()
    {
        ImmutableArray<PlayerSheet> sheets = _game.SheetsAt("Player01", 3);

        sheets.Length.ShouldBe(4);
        sheets[^1].View.Turn.ShouldBe((ushort)3);
        sheets[^1].Commands.ShouldBeEmpty();
        sheets[2].Commands.ShouldBe(_game.Sheets("Player01")[2].Commands);
    }

    [Test]
    public void SheetsAt_AfterTheEnd_IsTheWholeGame()
    {
        _game.SheetsAt("Player01", _game.LastTurn + 10).Length.ShouldBe(_game.Turns.Length);
    }

    [Test]
    public void Play_ABotForTheWrongNumberOfSeats_Throws()
    {
        Should.Throw<ArgumentException>(() => SampleGame.Play(MapGeneratorOptions.Guarded, ["rules"]));
    }
}
