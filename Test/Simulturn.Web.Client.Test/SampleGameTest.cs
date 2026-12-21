using Shouldly;
using Simulturn.Core.Setup;
using Simulturn.Web.Client.MapTool;

namespace Simulturn.Web.Client.Test;

public sealed class SampleGameTest
{
    [Test]
    public void Play_KeepsTheStateOfEveryTurnFromTheStartToTheEnd()
    {
        SampleGame game = SampleGame.Play(MapGeneratorOptions.Guarded, ["rules", "random"]);

        game.States.Select(state => (int)state.Turn).ShouldBe(Enumerable.Range(0, game.Result.Turns + 1));
    }

    [Test]
    public void Play_ABotForTheWrongNumberOfSeats_Throws()
    {
        Should.Throw<ArgumentException>(() => SampleGame.Play(MapGeneratorOptions.Guarded, ["rules"]));
    }
}
