using System.Globalization;
using System.Text;
using Simulturn.Core.Analysis;

namespace Simulturn.Lab.Arena;

/// <summary>
/// Renders an arena result as text tables: one block per pairing, and every bot against every other one.
/// </summary>
public static class ArenaTable
{
    public static string Render(ArenaResult result)
    {
        StringBuilder table = new();
        table.AppendLine(CultureInfo.InvariantCulture, $"Engine {result.EngineVersion}");
        foreach (var pairing in result.Rows.GroupBy(x => x.Bots))
        {
            PerBot<string> headings = [.. pairing.Key.Select(x => $"Wins of {x} (95 %)")];
            int width = Math.Max(WinsWidth, headings.Max(x => x.Length));

            table.AppendLine();
            table.AppendLine(CultureInfo.InvariantCulture, $"{string.Join(" against ", pairing.Key)}, seat of {pairing.Key[0]}");
            table.Append(CultureInfo.InvariantCulture, $"  {"Map",-17}{"Seat",4}{"Games",7}{"Repeats",9}{"Draws",7}{"Turns",8}");
            table.AppendLine(string.Concat(headings.Select(x => "  " + x.PadRight(width))).TrimEnd());
            foreach (ArenaRow row in pairing)
            {
                table.Append(CultureInfo.InvariantCulture, $"  {row.Map,-17}{row.Seat,4}{row.Games,7}{row.Repeats,9}{row.Draws,7}{row.AverageTurns,8:F0}");
                table.AppendLine(string.Concat(row.Bots.Places.Select(bot => "  " + Wins(row, bot).PadRight(width))).TrimEnd());
            }
        }
        return table.ToString();
    }

    /// <summary>
    /// How every bot does against every other one, over all map types and both seats: a line per
    /// bot with its win rate against the bot of each column, the one against all of them last. The
    /// strongest bot comes first. Bots that did not meet have a dash.
    /// </summary>
    public static string RenderCross(ArenaResult result)
    {
        ILookup<string, Meeting> meetings = result.Rows
            .SelectMany(row => row.Bots.Places.SelectMany(bot => row.Bots.Places
                .Where(other => row.Bots[other] != row.Bots[bot])
                .Select(other => new Meeting(row.Bots[bot], row.Bots[other], row.Wins[bot], row.Games))))
            .ToLookup(x => x.Bot);
        ImmutableArray<string> bots = [.. result.Options.Bots.Distinct().OrderByDescending(x => ShareOf(meetings[x]) ?? 0)];
        int width = Math.Max(5, bots.Max(x => x.Length)) + 2;

        StringBuilder table = new();
        table.AppendLine("Games won by the bot of the line against the bot of the column, over all maps and seats");
        table.AppendLine(string.Concat(bots.Append("all").Select(x => x.PadLeft(width)).Prepend(string.Empty.PadRight(width + 2))));
        foreach (string bot in bots)
        {
            IEnumerable<string> shares = bots
                .Select(opponent => ShareOf(meetings[bot].Where(x => x.Opponent == opponent)))
                .Append(ShareOf(meetings[bot]))
                .Select(x => x is { } share ? share.ToString("P0", CultureInfo.InvariantCulture) : "-");
            table.AppendLine(string.Concat(shares.Select(x => x.PadLeft(width)).Prepend($"  {bot.PadRight(width)}")));
        }
        return table.ToString();
    }

    /// <summary>The games of a bot against another one in one row of the result.</summary>
    private sealed record Meeting(string Bot, string Opponent, int Wins, int Games);

    /// <summary>The share of won games, null without a game.</summary>
    private static double? ShareOf(IEnumerable<Meeting> meetings)
    {
        int games = meetings.Sum(x => x.Games);
        return games == 0 ? null : (double)meetings.Sum(x => x.Wins) / games;
    }

    /// <summary>The width of the wins of a bot with the widest numbers.</summary>
    private const int WinsWidth = 31;

    private static string Wins(ArenaRow row, int bot)
    {
        WinRate rate = row.WinRates[bot];
        return string.Create(CultureInfo.InvariantCulture, $"{row.Wins[bot],5}  {rate.Rate,5:P0} ({rate.Low:P0} to {rate.High:P0})");
    }

    /// <summary>
    /// One line per different game and bot of the run: the game, who won it (empty when nobody did), the
    /// bot of the line and every entry of its ledger at the end of the game.
    /// </summary>
    public static string RenderGamesCsv(ArenaResult result)
    {
        StringBuilder csv = new();
        csv.AppendLine($"FirstBot,SecondBot,Map,MapSeed,Seat,End,Turns,RemainingMatter,Winner,Bot,{string.Join(",", LedgerEntries.All.Select(x => x.Name))}");
        foreach (ArenaGameResult game in result.Games)
        {
            foreach (int bot in game.Key.Bots.Places)
            {
                csv.AppendLine(CultureInfo.InvariantCulture,
                    $"{string.Join(",", game.Key.Bots)},{game.Key.Map},{game.Key.MapSeed},{game.Key.Seat},{game.End},{game.Turns},{game.RemainingMatter},{game.WinnerName},{game.Key.Bots[bot]},{string.Join(",", LedgerEntries.All.Select(x => x.Value(game.Ledgers[bot])))}");
            }
        }
        return csv.ToString();
    }
}
