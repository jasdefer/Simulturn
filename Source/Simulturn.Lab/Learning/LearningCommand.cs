using System.Globalization;
using Microsoft.Extensions.Configuration;
using Simulturn.Bots;
using Simulturn.Bots.Catalog.Search;
using Simulturn.Core.Setup;
using Simulturn.Lab.Arena;

namespace Simulturn.Lab.Learning;

/// <summary>
/// The <c>learn</c> study of the lab: learns the strategies of the <see cref="StrategistBot"/>
/// anew, starting from the ones it has, and writes the file that holds them. The bot plays by the
/// new numbers once the file replaces the one in the source.
/// </summary>
public static class LearningCommand
{
    public const string DefaultProfile = "full";

    /// <summary>
    /// The file of <see cref="LearnedStrategies"/> with the numbers in it.
    /// </summary>
    private const string FileName = "LearnedStrategies.Numbers.cs";

    /// <summary>
    /// The learned strategies, each with the map type it is learned on.
    /// </summary>
    private static readonly ImmutableArray<(string Name, MapType Map, Strategy Strategy)> _kinds =
    [
        (nameof(LearnedStrategies.HomeOnly), MapType.HomeOnly, LearnedStrategies.HomeOnly),
        (nameof(LearnedStrategies.FreeFields), MapType.Expansions, LearnedStrategies.FreeFields),
        (nameof(LearnedStrategies.Guarded), MapType.Guarded, LearnedStrategies.Guarded)
    ];

    /// <summary>
    /// How others may play. The first is the plain strategy, the two with few dots attack early.
    /// </summary>
    private static readonly ImmutableArray<Strategy> _styles =
    [
        new(),
        new() { Fields = 2 },
        new() { Fields = 3 },
        new() { EarlyTrainingBuildings = 2, DotLimit = 9, AttackRatio = 1.1 },
        new() { EarlyTrainingBuildings = 3, DotLimit = 12, AttackRatio = 1.2 },
        new() { AttackRatio = 2 }
    ];

    public static int Run(IConfiguration configuration, TextWriter output)
    {
        string profile = configuration["profile"] ?? DefaultProfile;
        IConfigurationSection section = configuration.GetSection($"Learning:Profiles:{profile}");
        if (!section.Exists())
        {
            IEnumerable<string> known = configuration.GetSection("Learning:Profiles").GetChildren().Select(x => x.Key);
            output.WriteLine($"There is no learning profile '{profile}'. Known: {string.Join(", ", known)}.");
            return 2;
        }
        LearningOptions options = ReadOptions(configuration, section);
        int horizon = ReadNumber(configuration, section, "Horizon", 0);
        ImmutableArray<string> maps = [.. (configuration["Maps"] ?? string.Join(',', _kinds.Select(x => x.Map))).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)];
        foreach (string map in maps)
        {
            if (!_kinds.Any(x => x.Map.ToString() == map))
            {
                throw new ArgumentException($"Nothing is learned on the map '{map}'. Known: {string.Join(", ", _kinds.Select(x => x.Map))}.");
            }
        }

        string folder = configuration["OutputFolder"] ?? "measurements";
        Directory.CreateDirectory(folder);
        string path = Path.GetFullPath(Path.Combine(folder, FileName));
        Dictionary<string, Strategy> strategies = _kinds.ToDictionary(x => x.Name, x => x.Strategy);
        foreach ((string name, MapType map, Strategy strategy) in _kinds.Where(x => maps.Contains(x.Map.ToString())))
        {
            // Nearly the maps people play, where it has to be good, and varied ones, so that it is good for more than these.
            ArenaMap[] played = [.. ArenaMaps.All.Where(x => x.Name == $"Near{map}" || x.Name == $"Varied{map}")];
            output.WriteLine($"{name}: {options.Rounds} rounds of {options.GamesPerRound} games on {string.Join(" and ", played.Select(x => x.Name))}");
            LearningResult result = LearningStudy.Run(options, played, strategy, _styles, Player,
                (round, _) => output.WriteLine($"  round {round} at {DateTime.Now:HH:mm:ss}"));
            output.WriteLine("  Won against all other candidates and the fixed styles:");
            foreach (LearningCandidate candidate in result.Candidates)
            {
                string which = candidate.Round == 0 ? "start" : $"round {candidate.Round}";
                output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"  {which,-10} {candidate.WinRate,6:0.0 %}{(candidate == result.Best ? "  best" : "")}"));
            }
            // Written after every strategy: a run takes hours, and what is learned should not be lost with the rest.
            strategies[name] = result.Best.Strategy;
            File.WriteAllText(path, StrategyFile.Render([.. _kinds.Select(x => (x.Name, strategies[x.Name]))]));
        }
        output.WriteLine($"Written to {path}. The bot plays by it once it replaces the file of the same name in Source/Simulturn.Bots/Catalog/Search.");
        return 0;

        IBot Player(Strategy strategy) => new StrategistBot(new StrategistBotOptions() { Strategy = strategy, Horizon = horizon });
    }

    private static LearningOptions ReadOptions(IConfiguration configuration, IConfigurationSection profile)
    {
        LearningOptions defaults = new();
        return defaults with
        {
            Rounds = ReadNumber(configuration, profile, nameof(LearningOptions.Rounds), defaults.Rounds),
            GamesPerRound = ReadNumber(configuration, profile, nameof(LearningOptions.GamesPerRound), defaults.GamesPerRound),
            RoundsPerCandidate = ReadNumber(configuration, profile, nameof(LearningOptions.RoundsPerCandidate), defaults.RoundsPerCandidate),
            FinalMaps = ReadNumber(configuration, profile, nameof(LearningOptions.FinalMaps), defaults.FinalMaps),
            Seed = ReadNumber(configuration, profile, nameof(LearningOptions.Seed), defaults.Seed),
            Threads = ReadNumber(configuration, profile, nameof(LearningOptions.Threads), defaults.Threads)
        };
    }

    private static int ReadNumber(IConfiguration configuration, IConfigurationSection profile, string key, int fallback)
    {
        string? value = configuration[key] ?? profile[key];
        return value is null ? fallback : int.Parse(value, CultureInfo.InvariantCulture);
    }
}
