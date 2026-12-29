using Simulturn.Bots;
using Simulturn.Bots.Catalog;
using Simulturn.Bots.Catalog.Search;
using Simulturn.Core.Rules.Model;
using Simulturn.Lab.Arena;

namespace Simulturn.Lab.Learning;

/// <summary>
/// Learns the numbers of a <see cref="Strategy"/> from games of the strategy against itself.
/// <para>
/// In every game both sides play with numbers a little off the current ones, all of them at once.
/// Over thousands of games a regression tells for each number whether more or less of it won more
/// often, and the numbers move that way. So one game says something about every number, and it does
/// not matter much how many there are.
/// </para>
/// <para>
/// Two things keep the learning from running in a circle, where the numbers of today beat the ones
/// of yesterday and lose to the ones of last week: half of the games are against fixed styles and
/// earlier numbers, and what counts at the end is not the last state but the one that does best
/// against all the others.
/// </para>
/// </summary>
public static class LearningStudy
{
    /// <summary>
    /// The maps of the learning. They lie far from the small seeds the arena is run with.
    /// </summary>
    private const int FirstMapSeed = 1_000_000;
    private const int FirstFinalMapSeed = 3_000_000;

    /// <summary>
    /// How much less a game counts with every round it is old, and from when on it is forgotten.
    /// </summary>
    private const double Fading = 0.85;
    private const double Forgotten = 0.05;

    /// <summary>
    /// How far a number is varied, in steps of the number: at the start, and the least and the most.
    /// </summary>
    private const double FirstSpread = 0.7;
    private const double LeastSpread = 0.2;
    private const double MostSpread = 1;

    private const int MostEarlierStates = 6;

    /// <param name="maps">Where the games are played, on each as many as on every other one.</param>
    /// <param name="styles">Strategies that stay opponents to the end: how others may play.</param>
    /// <param name="player">Makes the bot that plays by a strategy.</param>
    /// <param name="onCandidate">Is told of every candidate as soon as it is found.</param>
    public static LearningResult Run(
        LearningOptions options,
        IReadOnlyList<ArenaMap> maps,
        Strategy start,
        IReadOnlyList<Strategy> styles,
        Func<Strategy, IBot> player,
        Action<int, Strategy>? onCandidate = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(options.Rounds, 1, nameof(options));
        ArgumentOutOfRangeException.ThrowIfLessThan(options.GamesPerRound, 1, nameof(options));
        ArgumentOutOfRangeException.ThrowIfLessThan(options.RoundsPerCandidate, 1, nameof(options));
        ArgumentOutOfRangeException.ThrowIfLessThan(options.FinalMaps, 1, nameof(options));

        Random random = new(options.Seed);
        State state = State.Of(start);
        List<Rival> rivals = [.. styles.Select((x, i) => new Rival(i, State.Of(x).Mean))];
        int nextRival = rivals.Count;
        List<Lesson> lessons = [];
        List<(int Round, Strategy Strategy)> candidates = [(0, state.ToStrategy(start))];
        for (int round = 1; round <= options.Rounds; round++)
        {
            lessons.AddRange(Play(options, maps, start, state, rivals, player, random, round));
            lessons.RemoveAll(x => Weight(round, x) < Forgotten);
            state = Learn(state, lessons, round);
            if (round % options.RoundsPerCandidate == 0 || round == options.Rounds)
            {
                Strategy candidate = state.ToStrategy(start);
                candidates.Add((round, candidate));
                onCandidate?.Invoke(round, candidate);
                rivals.Add(new Rival(nextRival++, state.Mean));
                if (rivals.Count > styles.Count + MostEarlierStates)
                {
                    rivals.RemoveAt(styles.Count);
                }
            }
        }
        return Compare(options, maps, candidates, styles, player);
    }

    private static double Weight(int round, Lesson lesson) => Math.Pow(Fading, round - lesson.Round);

    private static List<Lesson> Play(LearningOptions options, IReadOnlyList<ArenaMap> maps, Strategy start, State state, List<Rival> rivals, Func<Strategy, IBot> player, Random random, int round)
    {
        List<(double[] Own, double[] Other, int? Rival, int MapSeed, int Seat)> games = [];
        for (int game = 0; game < options.GamesPerRound; game++)
        {
            double[] own = state.Vary(state.Mean, random);
            Rival? rival = rivals.Count == 0 || random.Next(2) == 0 ? null : rivals[random.Next(rivals.Count)];
            double[] other = state.Vary(rival?.Position ?? state.Mean, random);
            games.Add((own, other, rival?.Number, FirstMapSeed + random.Next(1_000_000), random.Next(2)));
        }
        var lessons = new Lesson[games.Count];
        Parallel.For(0, games.Count, Threads(options), index =>
        {
            (double[] own, double[] other, int? rival, int mapSeed, int seat) = games[index];
            double result = Result(options, maps[index % maps.Count], mapSeed, seat, player(State.ToStrategy(own, start)), player(State.ToStrategy(other, start)));
            lessons[index] = new Lesson(own, other, rival, round, result);
        });
        return [.. lessons];
    }

    /// <summary>
    /// 1 where the first bot wins, 0 where it loses, a half for a game without a winner.
    /// </summary>
    private static double Result(LearningOptions options, ArenaMap map, int mapSeed, int seat, IBot first, IBot second)
    {
        GameSettings settings = map.Create(mapSeed);
        string own = settings.PlayerIds[seat];
        Dictionary<string, IBot> bots = new() { { own, first }, { settings.PlayerIds[1 - seat], second } };
        // The learning plays through the match itself: of a game it needs the winner and nothing else.
        MatchResult match = Match.Play(settings, bots, options.Limits);
        return match.WinnerId is null ? 0.5 : match.WinnerId == own ? 1 : 0;
    }

    /// <summary>
    /// Moves every number towards where the games were won.
    /// </summary>
    private static State Learn(State state, List<Lesson> lessons, int round)
    {
        int count = StrategyNumbers.All.Length;
        Dictionary<int, int> rivals = [];
        foreach (Lesson lesson in lessons)
        {
            if (lesson.Rival is int rival && !rivals.ContainsKey(rival))
            {
                rivals.Add(rival, (2 * count) + rivals.Count);
            }
        }
        // A line and a curve per number, which together have a highest point, and the strength of every rival.
        int features = (2 * count) + rivals.Count;
        Observation[] observations = new Observation[lessons.Count];
        for (int index = 0; index < lessons.Count; index++)
        {
            Lesson lesson = lessons[index];
            double[] values = new double[features];
            for (int i = 0; i < count; i++)
            {
                double own = lesson.Own[i] - state.Mean[i];
                values[i] = own;
                values[count + i] = own * own;
                if (lesson.Rival is null)
                {
                    double other = lesson.Other[i] - state.Mean[i];
                    values[i] -= other;
                    values[count + i] -= other * other;
                }
            }
            if (lesson.Rival is int rival)
            {
                values[rivals[rival]] = 1;
            }
            observations[index] = new Observation(values, lesson.Result, Weight(round, lesson));
        }
        Fit fit = LogisticRegression.Of(observations, features, ridge: 4);

        double[] mean = new double[count];
        double[] spread = new double[count];
        for (int i = 0; i < count; i++)
        {
            double slope = fit.Weights[i];
            double bend = -fit.Weights[count + i];
            double sureness = slope * slope / Math.Max(1e-12, fit.Errors[i] * fit.Errors[i]);
            // What chance alone could have shown moves nothing, and no round moves a number far.
            double trust = Math.Max(0, 1 - (1 / Math.Max(1e-9, sureness)));
            double top = slope / (2 * Math.Max(bend, 0.02 / (state.Spread[i] * state.Spread[i])));
            StrategyNumber number = StrategyNumbers.All[i];
            mean[i] = Math.Clamp(
                state.Mean[i] + Math.Clamp(trust * top, -0.5 * state.Spread[i], 0.5 * state.Spread[i]),
                number.Lowest / number.Step,
                number.Highest / number.Step);
            // A number that matters is varied less than one that hardly does, so that both cost about the same.
            double wanted = bend > 0 ? Math.Sqrt(0.03 / bend) : MostSpread;
            spread[i] = Math.Pow(state.Spread[i], 0.85) * Math.Pow(Math.Clamp(wanted, LeastSpread, MostSpread), 0.15);
        }
        return new State(mean, spread);
    }

    /// <summary>
    /// Lets every candidate play every other one and the styles, all on the same maps.
    /// </summary>
    private static LearningResult Compare(LearningOptions options, IReadOnlyList<ArenaMap> maps, List<(int Round, Strategy Strategy)> candidates, IReadOnlyList<Strategy> styles, Func<Strategy, IBot> player)
    {
        Strategy[] all = [.. candidates.Select(x => x.Strategy), .. styles];
        List<(int First, int Second, int MapSeed, int Seat)> games =
        [
            .. from first in Enumerable.Range(0, candidates.Count)
               from second in Enumerable.Range(first + 1, all.Length - first - 1)
               from mapSeed in Enumerable.Range(FirstFinalMapSeed, options.FinalMaps)
               from seat in (int[])[0, 1]
               select (first, second, mapSeed, seat)
        ];
        double[] results = new double[games.Count];
        Parallel.For(0, games.Count, Threads(options), index =>
        {
            (int first, int second, int mapSeed, int seat) = games[index];
            results[index] = Result(options, maps[mapSeed % maps.Count], mapSeed, seat, player(all[first]), player(all[second]));
        });
        double[] won = new double[all.Length];
        for (int index = 0; index < games.Count; index++)
        {
            won[games[index].First] += results[index];
            won[games[index].Second] += 1 - results[index];
        }
        double played = 2.0 * options.FinalMaps * (all.Length - 1);
        return new LearningResult([.. candidates.Select((x, i) => new LearningCandidate(x.Round, x.Strategy, won[i] / played))]);
    }

    private static ParallelOptions Threads(LearningOptions options)
    {
        return new ParallelOptions() { MaxDegreeOfParallelism = options.Threads > 0 ? options.Threads : -1 };
    }

    /// <summary>
    /// An opponent that stays the same: a style or the numbers of an earlier round. How strong it
    /// is, the regression finds out by its number.
    /// </summary>
    private sealed record Rival(int Number, double[] Position);

    /// <summary>
    /// What one game taught: the numbers of both sides and who won. <see cref="Rival"/> is null in a game of the numbers against themselves.
    /// </summary>
    private sealed record Lesson(double[] Own, double[] Other, int? Rival, int Round, double Result);

    /// <summary>
    /// Where the learning stands: every number of <see cref="StrategyNumbers"/> in units of its
    /// step, and how far around it the next games try.
    /// </summary>
    private sealed record State(double[] Mean, double[] Spread)
    {
        public static State Of(Strategy strategy)
        {
            return new State(
                [.. StrategyNumbers.All.Select(x => x.Read(strategy) / x.Step)],
                [.. StrategyNumbers.All.Select(_ => FirstSpread)]);
        }

        public Strategy ToStrategy(Strategy basis) => ToStrategy(Mean, basis);

        /// <param name="basis">Gives what is not learned.</param>
        public static Strategy ToStrategy(double[] position, Strategy basis)
        {
            return StrategyNumber.Write(basis, StrategyNumbers.All, [.. position.Select((x, i) => x * StrategyNumbers.All[i].Step)]);
        }

        public double[] Vary(double[] position, Random random)
        {
            double[] varied = new double[position.Length];
            for (int i = 0; i < varied.Length; i++)
            {
                StrategyNumber number = StrategyNumbers.All[i];
                varied[i] = Math.Clamp(position[i] + (Spread[i] * Normal(random)), number.Lowest / number.Step, number.Highest / number.Step);
            }
            return varied;
        }

        /// <summary>
        /// A roll of the normal distribution (Box and Muller).
        /// </summary>
        private static double Normal(Random random)
        {
            return Math.Sqrt(-2 * Math.Log(1 - random.NextDouble())) * Math.Cos(2 * Math.PI * random.NextDouble());
        }
    }
}

/// <summary>
/// The numbers after a round and how often they won against all other candidates and styles.
/// </summary>
public sealed record LearningCandidate(int Round, Strategy Strategy, double WinRate);

/// <summary>
/// The candidates of a run, the start first.
/// </summary>
public sealed record LearningResult(ImmutableArray<LearningCandidate> Candidates)
{
    public LearningCandidate Best { get; } = Candidates.MaxBy(x => x.WinRate)!;
}
