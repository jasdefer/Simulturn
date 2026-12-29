using Simulturn.Bots.Catalog.Search;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Bots.Test;

public sealed class LookaheadTest
{
    private const int Horizon = 6;

    /// <summary>
    /// Never attacks, whatever the odds.
    /// </summary>
    private static readonly Intent _plain = new(new Strategy() { AttackRatio = double.PositiveInfinity });

    private static ImmutableDictionary<string, Intent> Reply => ImmutableDictionary<string, Intent>.Empty.Add(LineGame.Opponent, _plain);

    [Test]
    public void ArmyThatCanRazeTheOpponent_IsSentThereAlthoughTheStrategyNeverAttacks()
    {
        GameState state = new(LineGame.Create(new Army() { Square = 12 }, Army.Empty, matter: 0));

        Intent best = Lookahead.Best(state, LineGame.Player, _plain, before: null, [Reply], Horizon);

        best.Goal!.Value.Hexagon.ShouldBe(LineGame.OpponentStart);
    }

    [Test]
    [Arguments(2000, 2)]
    [Arguments(10000, 1)]
    public void FieldThatRunsOutSoon_MakesThePlayerWantASecondOne(int matter, int fields)
    {
        // The strategy alone wants one field, and the own one still counts as one. The free field in the center holds plenty.
        GameState state = new(LineGame.Create(new Army() { Dot = 12 }, new Army() { Dot = 12 }, matter, startMatter: 1000, centerMatter: 10000));

        Intent best = Lookahead.Best(state, LineGame.Player, _plain, before: null, [Reply], horizon: 10);

        best.Strategy.Fields.ShouldBe(fields);
    }

    [Test]
    public void WithThreats_TheReplyComesFirstAndTheThreatsOnlyAddAGoal()
    {
        Intent reply = _plain with { Training = (Unit.Circle, 3) };
        GameState state = new(LineGame.Create(new Army() { Square = 2 }, new Army() { Square = 4 }));

        var replies = Lookahead.WithThreats(state, LineGame.Player, _plain, Reply.SetItem(LineGame.Opponent, reply), Horizon);

        replies.Length.ShouldBe(3);
        replies[0][LineGame.Opponent].ShouldBe(reply);
        foreach (var threat in replies.Skip(1))
        {
            threat[LineGame.Opponent].Goal.ShouldNotBeNull();
            (threat[LineGame.Opponent] with { Goal = null }).ShouldBe(reply);
        }
    }

    [Test]
    public void WithThreats_AnOpponentWithoutAnArmyThreatensNothing()
    {
        GameState state = new(LineGame.Create(new Army() { Square = 2 }, new Army() { Dot = 5 }));

        var replies = Lookahead.WithThreats(state, LineGame.Player, _plain, Reply, Horizon);

        replies.Length.ShouldBe(1);
    }
}
