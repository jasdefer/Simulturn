using Simulturn.Bots;
using Simulturn.Bots.Catalog.Search;
using Simulturn.Bots.Test;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Setup;
using Simulturn.Lab.Arena;
using Simulturn.Lab.Learning;
using Simulturn.Test.Common;

namespace Simulturn.Lab.Test;

public sealed class LearningStudyTest
{
    private static readonly Army _twentySquares = new() { Square = 20 };

    /// <summary>
    /// The players start next to each other, each with a free hexagon behind it. Whoever strikes on
    /// the first turn wins against whoever leaves its start, every other game is a draw.
    /// </summary>
    private static readonly ArenaMap _duel = new("Duel", seed => TestSettings.Create(Maps.Line(0, 3)
        .SetItem(new Hexagon(1, 0), Maps.Start("Player01", matter: 0, army: _twentySquares))
        .SetItem(new Hexagon(2, 0), Maps.Start("Player02", matter: 0, army: _twentySquares))) with
    {
        Seed = seed
    });

    /// <summary>
    /// Strikes with an attack ratio below 1 and leaves its start otherwise. No other number matters.
    /// </summary>
    private static IBot Player(Strategy strategy)
    {
        return ScriptedBot.OnFirstTurn(view =>
        {
            Hexagon start = view.PlayerState.Armies.Keys.Single();
            bool isFirst = start == new Hexagon(1, 0);
            int step = isFirst == strategy.AttackRatio < 1 ? 1 : -1;
            return ScriptedBot.Move(start, new Hexagon((short)(start.X + step), 0), _twentySquares);
        });
    }

    private static readonly LearningOptions _options = new()
    {
        Rounds = 6,
        GamesPerRound = 200,
        RoundsPerCandidate = 2,
        FinalMaps = 1,
        Limits = new MatchLimits() { StallTurns = 2, MaxTurns = 5 }
    };

    [Test]
    public void Learning_MovesANumberToWhereTheGamesAreWon()
    {
        Strategy start = new() { AttackRatio = 1.1 };

        LearningResult result = LearningStudy.Run(_options, [_duel], start, [], Player);

        result.Candidates.Select(x => x.Round).ShouldBe([0, 2, 4, 6]);
        result.Best.Strategy.AttackRatio.ShouldBeLessThan(1);
        result.Best.WinRate.ShouldBeGreaterThan(result.Candidates[0].WinRate);
    }

    [Test]
    public void SameOptions_LearnTheSameNumbersOnAnyNumberOfThreads()
    {
        Strategy start = new() { AttackRatio = 1.1 };
        Strategy[] styles = [new() { AttackRatio = 2 }];

        LearningResult first = LearningStudy.Run(_options with { Threads = 1 }, [_duel], start, styles, Player);
        LearningResult second = LearningStudy.Run(_options with { Threads = 4 }, [_duel], start, styles, Player);

        second.Candidates.ShouldBe(first.Candidates);
    }

    [Test]
    public void Games_AreSpreadOverAllMaps()
    {
        System.Collections.Concurrent.ConcurrentBag<string> played = [];
        ArenaMap[] maps = [Watched("First"), Watched("Second")];

        LearningStudy.Run(_options with { Rounds = 1, FinalMaps = 2 }, maps, new Strategy(), [], Player);

        played.Count(x => x == "First").ShouldBe(played.Count / 2);
        played.Count(x => x == "Second").ShouldBe(played.Count / 2);

        ArenaMap Watched(string name) => new(name, seed =>
        {
            played.Add(name);
            return _duel.Create(seed);
        });
    }

    [Test]
    public void WhatIsNotLearned_StaysAsItWas()
    {
        Strategy start = new() { AttackRatio = 1.1, Research = false };

        LearningResult result = LearningStudy.Run(_options, [_duel], start, [], Player);

        result.Candidates.ShouldAllBe(x => !x.Strategy.Research);
    }
}
