using Simulturn.Bots.Catalog.Search;
using Simulturn.Core.Rules.Model;

namespace Simulturn.Bots.Test;

public sealed class IntentTest
{
    [Test]
    public void LastsAsManyTurnsAsItSays()
    {
        Intent intent = new(new Strategy()) { March = LineGame.Next, Goal = (LineGame.OpponentStart, 2), Training = (Unit.Circle, 1) };

        Intent second = intent.Next();
        Intent third = second.Next();

        second.ShouldBe(new Intent(intent.Strategy) { Goal = (LineGame.OpponentStart, 1) });
        third.IsPlain.ShouldBeTrue();
        third.Next().ShouldBe(third);
    }
}
