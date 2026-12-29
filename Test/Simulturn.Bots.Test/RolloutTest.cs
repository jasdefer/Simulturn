using Simulturn.Bots.Catalog.Search;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Bots.Test;

public sealed class RolloutTest
{
    private const string Player = LineGame.Player;
    private const string Opponent = LineGame.Opponent;

    [Test]
    public void VictoryNow_IsWorthMoreThanTheSameVictoryLater()
    {
        // The same army razes the undefended base from three, two and one hexagon away.
        GameSettings settings = LineGame.Create(new Army() { Square = 12 }, Army.Empty, matter: 0);
        GameState near = new(settings);
        near = LineGame.After(near, (Player, LineGame.Start, LineGame.Next, new Army() { Square = 12 }));
        GameState nearer = LineGame.After(near, (Player, LineGame.Next, LineGame.Center, new Army() { Square = 12 }));
        GameState nearest = LineGame.After(nearer, (Player, LineGame.Center, LineGame.OpponentNext, new Army() { Square = 12 }));
        Intent plain = new(new Strategy());
        Dictionary<string, Intent> intents = new() { { Player, plain }, { Opponent, plain } };

        double[] values = [.. new[] { near, nearer, nearest }.Select(x => Rollout.Play(x, Player, intents, turns: 15))];

        values[0].ShouldBeGreaterThan(1);
        values[1].ShouldBeGreaterThan(values[0]);
        values[2].ShouldBeGreaterThan(values[1]);
    }
}
