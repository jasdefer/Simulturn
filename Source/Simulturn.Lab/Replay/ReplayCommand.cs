using System.Globalization;
using Microsoft.Extensions.Configuration;
using Simulturn.Bots.Catalog;
using Simulturn.Lab.Arena;

namespace Simulturn.Lab.Replay;

/// <summary>
/// Runs the replay study from the configuration: reads the game, plays it, prints the ledgers
/// of the game and writes the ledgers of every turn and the course of the game to files.
/// </summary>
public static class ReplayCommand
{
    /// <summary>
    /// Plays one game of the arena profile <c>--profile</c>: the first two bots and the first map
    /// of the profile or of <c>--Bots</c> and <c>--Maps</c>, with <c>--MapSeed</c> and <c>--Seat</c>
    /// (both 1 when missing); <c>--Every</c> is how often the course shows what the bots hold (10 when missing). The limits are the ones of the profile, so the game ends as in the run.
    /// </summary>
    /// <returns>The exit code: 0 after a replay, 2 when the game is not named.</returns>
    public static int Run(IConfiguration configuration, TextWriter output)
    {
        if (ArenaCommand.ReadProfile(configuration, output) is not { } profile)
        {
            return 2;
        }

        ArenaOptions options = profile.Options;
        if (options.Bots.Length < 2 || options.Maps.IsEmpty)
        {
            output.WriteLine("A replay needs two bots and a map: --Bots <first>,<second> --Maps <map> --MapSeed <seed> --Seat <1|2, the seat of the first bot>");
            return 2;
        }
        ArenaGameKey key = new([options.Bots[0], options.Bots[1]], options.Maps[0], ReadNumber(configuration, "MapSeed"), ReadNumber(configuration, "Seat"));

        PlayedGame replay = ArenaStudy.Replay(key, options.Limits, BotCatalog.All, ArenaMaps.All);
        output.Write(ReplayTable.Render(replay));

        string folder = configuration["OutputFolder"] ?? "measurements";
        Directory.CreateDirectory(folder);
        string file = Path.Combine(folder, $"replay-{string.Join("-", key.Bots)}-{key.Map}-{key.MapSeed}-{key.Seat}.csv");
        File.WriteAllText(file, ReplayTable.RenderCsv(replay));
        string course = Path.ChangeExtension(file, null) + "-course.txt";
        File.WriteAllText(course, ReplayTable.RenderCourse(replay, configuration["Every"] is { } every ? int.Parse(every, CultureInfo.InvariantCulture) : 10));
        output.WriteLine();
        output.WriteLine($"Every turn written to {Path.GetFullPath(file)}");
        output.WriteLine($"The course written to {Path.GetFullPath(course)}");
        return 0;
    }

    private static int ReadNumber(IConfiguration configuration, string key)
    {
        return configuration[key] is { } value ? int.Parse(value, CultureInfo.InvariantCulture) : 1;
    }
}
