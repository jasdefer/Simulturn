using System.Collections.Immutable;
using System.Diagnostics;
using Simulturn.Bots;
using Simulturn.Bots.Catalog;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Setup;

namespace Simulturn.Web.Client.Measurement;

/// <summary>
/// How fast this device computes: one game between two rule bots and a fight, both on the
/// calling thread. It answers whether a bot may compute on the thread of the UI.
/// </summary>
public static class BrowserMeasurement
{
    private const string BotName = "rules";
    private const string MapName = nameof(MapGeneratorOptions.Guarded);
    private const int MapSeed = 1;
    private const int FightRuns = 2000;
    private static readonly int[] _botSeeds = [20261215, 4711];

    public static MeasurementResult Run()
    {
        MapGeneratorOptions map = MapGeneratorOptions.Playable.First(x => x.Name == MapName).Options with { Seed = MapSeed };
        GameSettings settings = DefaultSettings.Create(map);
        BotEntry entry = BotCatalog.All.First(x => x.Name == BotName);

        // The seeds only have to differ and stay the same from run to run, on every device.
        ImmutableArray<string> playerIds = settings.SeatOrder();
        Dictionary<string, TimedBot> timed = [];
        for (int seat = 0; seat < playerIds.Length; seat++)
        {
            timed[playerIds[seat]] = new TimedBot(entry.Create(_botSeeds[seat]));
        }
        Dictionary<string, IBot> bots = timed.ToDictionary(x => x.Key, IBot (x) => x.Value);

        long gameStart = Stopwatch.GetTimestamp();
        MatchResult match = Match.Play(settings, bots, new MatchLimits());
        double gameMilliseconds = Stopwatch.GetElapsedTime(gameStart).TotalMilliseconds;

        return new MeasurementResult(
            $"{BotName} against {BotName} on {MapName}, map seed {MapSeed}",
            match,
            gameMilliseconds,
            timed[playerIds[0]].Turns.ToImmutableArray(),
            FightRuns,
            FightMicroseconds(settings));
    }

    private static double FightMicroseconds(GameSettings settings)
    {
        Dictionary<string, Combatant> combatants = new()
        {
            ["A"] = new Combatant() { Army = new Army() { Triangle = 20, Circle = 15, Square = 10, Dot = 5 } },
            ["B"] = new Combatant() { Army = new Army() { Triangle = 12, Circle = 18, Square = 14 } }
        };

        long start = Stopwatch.GetTimestamp();
        for (int run = 0; run < FightRuns; run++)
        {
            Combat.Fight(settings, combatants);
        }
        return Stopwatch.GetElapsedTime(start).TotalMicroseconds / FightRuns;
    }
}

/// <summary>
/// <paramref name="BotTurns"/> holds the milliseconds of every turn of the bot on the first seat.
/// </summary>
public sealed record MeasurementResult(
    string Game,
    MatchResult Match,
    double GameMilliseconds,
    ImmutableArray<double> BotTurns,
    int FightRuns,
    double FightMicroseconds)
{
    public double Median(int from, int count)
    {
        double[] part = [.. BotTurns.Skip(from).Take(count).Order()];
        return part.Length == 0 ? 0 : part[part.Length / 2];
    }
}
