using Assembly = System.Reflection.Assembly;

namespace Simulturn.Games.Test;

public sealed class ScaffoldTest
{
    /// <summary>
    /// Holds the chain of projects together until the first type of Games has its own tests.
    /// </summary>
    [Test]
    public void GamesAssembly_Loads()
    {
        Assembly games = Assembly.Load("Simulturn.Games");

        games.GetName().Name.ShouldBe("Simulturn.Games");
    }
}
