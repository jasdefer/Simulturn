using System.Reflection;
using Simulturn.Bots;
using Simulturn.Bots.Catalog;
using Simulturn.Core.Analysis;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Extensions;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Lab.Arena;

/// <summary>
/// Lets bots play against each other and counts who wins: every pairing on every map with both
/// seat orders, so that neither the map nor the seat favours a bot unnoticed. Of every game it
/// keeps how it ended and the ledgers of both bots.
/// </summary>
public static class ArenaStudy
{
    private static readonly ImmutableArray<int> _seats = [1, 2];

    /// <summary>
    /// Plays the run of the options. The bots and the map types are looked up by name in the
    /// given lists, so a new bot or map needs no change here.
    /// </summary>
    /// <exception cref="ArgumentException">The options name fewer than two bots, no map, an unknown bot or map, or a map that is not for two players.</exception>
    /// <exception cref="ArenaGameException">A game of the run failed, for example because a bot issued invalid commands.</exception>
    public static ArenaResult Run(ArenaOptions options, IReadOnlyList<BotEntry> bots, IReadOnlyList<ArenaMap> maps)
    {
        if (options.Bots.Length < 2)
        {
            throw new ArgumentException("An arena run needs at least two bots.", nameof(options));
        }
        if (options.Maps.IsEmpty)
        {
            throw new ArgumentException("An arena run needs at least one map.", nameof(options));
        }
        ArgumentOutOfRangeException.ThrowIfLessThan(options.MapSeeds, 1, nameof(options));
        ArgumentOutOfRangeException.ThrowIfNegative(options.Threads, nameof(options));

        ImmutableArray<BotEntry> runBots = [.. options.Bots.Select(name => Find(bots, x => x.Name, name, "bot"))];
        ImmutableArray<ArenaMap> runMaps = [.. options.Maps.Select(name => Find(maps, x => x.Name, name, "map"))];

        // Every pairing plays on the same maps.
        ImmutableArray<(string Map, int Seed, GameSettings Settings)> runSettings =
        [
            .. from map in runMaps
               from mapSeed in Enumerable.Range(options.FirstMapSeed, options.MapSeeds)
               select (map.Name, mapSeed, CreateMap(map, mapSeed))
        ];

        // The number of the pairing keeps two pairings of bots with the same names apart.
        List<(int Pairing, ArenaGame Game)> games = [];
        int pairing = 0;
        for (int first = 0; first < runBots.Length; first++)
        {
            for (int second = first + 1; second < runBots.Length; second++)
            {
                pairing++;
                foreach ((string map, int mapSeed, GameSettings settings) in runSettings)
                {
                    foreach (int seat in _seats)
                    {
                        ArenaGameKey key = new([runBots[first].Name, runBots[second].Name], map, mapSeed, seat);
                        games.Add((pairing, new ArenaGame(key, [runBots[first], runBots[second]], settings)));
                    }
                }
            }
        }

        (int Pairing, ArenaGameResult Game, ulong Course)[] results = new (int, ArenaGameResult, ulong)[games.Count];
        try
        {
            ParallelOptions threads = new() { MaxDegreeOfParallelism = options.Threads > 0 ? options.Threads : -1 };
            Parallel.For(0, games.Count, threads, index =>
            {
                PlayedGame game = Play(games[index].Game, options.Limits);
                results[index] = (games[index].Pairing, game.Game, game.Course());
            });
        }
        catch (AggregateException exception) when (exception.InnerExceptions.OfType<ArenaGameException>().FirstOrDefault() is { } failed)
        {
            throw failed;
        }

        // The games of a row lie next to each other, in the order the rows are reported.
        List<(int Pairing, ArenaGameResult Game, ulong Course)> different =
        [
            .. results.DistinctBy(x => (x.Pairing, x.Game.Key.Map, x.Game.Key.Seat, x.Course))
        ];
        ImmutableArray<ArenaRow> rows =
        [
            .. different
                .GroupBy(x => (x.Pairing, x.Game.Key.Bots, x.Game.Key.Map, x.Game.Key.Seat), x => x.Game)
                .Select(row => new ArenaRow(
                    row.Key.Bots,
                    row.Key.Map,
                    row.Key.Seat,
                    Wins: [.. row.Key.Bots.Places.Select(bot => row.Count(x => x.Winner == bot))],
                    Draws: row.Count(x => x.Winner is null),
                    AverageTurns: row.Average(x => (double)x.Turns),
                    Repeats: options.MapSeeds - row.Count()))
        ];
        return new ArenaResult(options, EngineVersion(), rows, [.. different.Select(x => x.Game)]);
    }

    /// <summary>
    /// Plays one game of a run again, exactly as <see cref="Run"/> plays it, and keeps every turn
    /// of it. Nothing of a run is stored: the key of a game is all it takes.
    /// </summary>
    /// <exception cref="ArgumentException">The key names an unknown bot or map, a map that is not for two players, more or fewer than two bots, or a seat other than 1 and 2.</exception>
    /// <exception cref="ArenaGameException">The game failed, for example because a bot issued invalid commands.</exception>
    public static PlayedGame Replay(ArenaGameKey key, MatchLimits limits, IReadOnlyList<BotEntry> bots, IReadOnlyList<ArenaMap> maps)
    {
        if (!_seats.Contains(key.Seat))
        {
            throw new ArgumentException($"The seat of a game is 1 or 2, not {key.Seat}.", nameof(key));
        }
        if (key.Bots.Count != _seats.Length)
        {
            throw new ArgumentException($"A game of the arena has {_seats.Length} bots, not {key.Bots.Count}.", nameof(key));
        }
        PerBot<BotEntry> gameBots = [.. key.Bots.Select(name => Find(bots, x => x.Name, name, "bot"))];
        ArenaMap map = Find(maps, x => x.Name, key.Map, "map");
        return Play(new ArenaGame(key, gameBots, CreateMap(map, key.MapSeed)), limits);
    }

    /// <summary>
    /// The only place of the lab that plays a game: it keeps the ledgers of both bots for every
    /// turn on the way. A run keeps the end of it, a replay all of it.
    /// </summary>
    private static PlayedGame Play(ArenaGame game, MatchLimits limits)
    {
        ArenaGameKey key = game.Key;
        try
        {
            // The first bot of the key takes the player of its seat, the bots after it the players
            // after that one. The seed of a bot follows its place in the pairing, not its seat.
            ImmutableArray<string> seatOrder = game.Settings.PlayerIds;
            PerBot<string> playerIds = [.. key.Bots.Places.Select(bot => seatOrder[(key.Seat - 1 + bot) % seatOrder.Length])];
            ImmutableDictionary<string, IBot> bots = Seating.Seat(game.Settings, playerIds, game.Bots);

            // The match shows the start first, so the first ledgers are the ones of the start.
            ImmutableDictionary<string, MatterLedger>? ledgers = null;
            ImmutableArray<PlayedTurn>.Builder turns = ImmutableArray.CreateBuilder<PlayedTurn>();
            MatchResult match = Match.Play(game.Settings, bots, limits, turn =>
            {
                ImmutableDictionary<string, MatterLedger> after = ledgers is null ? Ledger.Start(turn.State) : Ledger.After(ledgers, turn);
                ledgers = after;
                turns.Add(new PlayedTurn(
                    turn.State.Turn,
                    turn.State.RemainingMatter.Values.Sum(),
                    [.. playerIds.Select(x => after[x])],
                    [.. playerIds.Select(x => HoldingsOf(turn, x))],
                    [.. turn.Report.Fights.OrderBy(x => x.Key).Select(x => FightOf(x.Key, x.Value, playerIds))],
                    [.. turn.Report.Destructions.Select(x => new PlayedDestruction(x.Hexagon, PlaceOf(playerIds, x.AttackerId), PlaceOf(playerIds, x.OwnerId), x.Buildings))]));
            });
            if (turns.Count == 0)
            {
                throw new InvalidOperationException("The match showed no state to its observer.");
            }

            int? winner = match.WinnerId is null ? null : playerIds.Places.Single(x => playerIds[x] == match.WinnerId);
            PlayedTurn last = turns[^1];
            ArenaGameResult result = new(key, winner, match.End, match.Turns, last.RemainingMatter, last.Ledgers);
            return new PlayedGame(result, match, turns.ToImmutable());
        }
        catch (Exception exception)
        {
            throw new ArenaGameException($"{key}: {exception.Message}", exception);
        }
    }

    private static Holdings HoldingsOf(TurnResult turn, string playerId)
    {
        PlayerState player = turn.State.PlayerStates[playerId];
        return new Holdings(player.Armies, player.Compounds.Values.Sum(), player.Compounds.Count(x => x.Value.Plane > 0));
    }

    private static PlayedFight FightOf(Hexagon hexagon, FightReport fight, PerBot<string> playerIds)
    {
        return new PlayedFight(
            hexagon,
            [.. playerIds.Select(x => fight.Armies.GetValueOrDefault(x))],
            [.. playerIds.Select(x => fight.Losses.GetValueOrDefault(x))],
            fight.Armies.GetValueOrDefault(Neutral.Id),
            fight.Losses.GetValueOrDefault(Neutral.Id));
    }

    private static int PlaceOf(PerBot<string> playerIds, string playerId)
    {
        return playerIds.Places.Single(x => playerIds[x] == playerId);
    }

    private static T Find<T>(IReadOnlyList<T> items, Func<T, string> name, string wanted, string kind)
    {
        foreach (T item in items)
        {
            if (name(item) == wanted)
            {
                return item;
            }
        }
        throw new ArgumentException($"There is no {kind} named '{wanted}'. Known: {string.Join(", ", items.Select(name))}.");
    }

    private static string EngineVersion()
    {
        Assembly engine = typeof(TurnResolution).Assembly;
        return engine.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? engine.GetName().Version?.ToString()
            ?? "unknown";
    }

    /// <summary>
    /// A game that can be played: its key with what the names of the key stand for. Which player
    /// each bot is follows from the seat of the key and the settings, <see cref="Play"/> works it out.
    /// </summary>
    private sealed record ArenaGame(ArenaGameKey Key, PerBot<BotEntry> Bots, GameSettings Settings);

    /// <summary>
    /// The settings of a map for a seed. The arena plays games of two players only, and the seed of
    /// the settings is the map seed: the bots get their dice from it.
    /// </summary>
    private static GameSettings CreateMap(ArenaMap map, int mapSeed)
    {
        GameSettings settings = map.Create(mapSeed);
        int players = settings.PlayerIds.Length;
        if (players != _seats.Length)
        {
            throw new ArgumentException($"The arena plays games of two players, the map {map.Name} has {players}.");
        }
        if (settings.Seed != mapSeed)
        {
            throw new ArgumentException($"The map {map.Name} gives settings with the seed {settings.Seed} for the map seed {mapSeed}.");
        }
        return settings;
    }
}

/// <summary>
/// A game of an arena run failed. The message names the game, so that it can be played again.
/// </summary>
public sealed class ArenaGameException(string message, Exception innerException) : Exception(message, innerException);
