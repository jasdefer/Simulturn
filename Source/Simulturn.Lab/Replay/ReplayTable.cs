using System.Globalization;
using System.Text;
using Simulturn.Core.Analysis;
using Simulturn.Core.Rules.Extensions;
using Simulturn.Core.Rules.Model;
using Simulturn.Lab.Arena;

namespace Simulturn.Lab.Replay;

/// <summary>
/// Renders a replay: the ledgers of the game as a text table and the ledgers of every turn as CSV.
/// </summary>
public static class ReplayTable
{
    /// <summary>
    /// The ledgers of the game, the bots next to each other.
    /// </summary>
    public static string Render(PlayedGame replay)
    {
        StringBuilder table = new();
        PlayedTurn last = replay.Turns[^1];
        string end = replay.Game.WinnerName is { } winner ? $"{replay.Result.End} of {winner}" : $"{replay.Result.End}";
        table.AppendLine(CultureInfo.InvariantCulture, $"{replay.Game.Key}");
        table.AppendLine(CultureInfo.InvariantCulture, $"{end} after {replay.Result.Turns} turns, {last.RemainingMatter} matter left on the map");
        table.AppendLine();
        table.AppendLine(CultureInfo.InvariantCulture, $"{"",-24}{string.Concat(replay.Game.Key.Bots.Select(x => x.PadLeft(12)))}");
        foreach (LedgerSection section in LedgerEntries.Sections)
        {
            table.AppendLine(section.Heading);
            foreach (LedgerEntry entry in section.Entries)
            {
                table.AppendLine(CultureInfo.InvariantCulture, $"  {entry.Name,-22}{string.Concat(last.Ledgers.Select(x => $"{entry.Value(x),12}"))}");
            }
        }
        return table.ToString();
    }

    /// <summary>
    /// One line per turn and bot with every entry of its ledger, summed up from the start of the game.
    /// </summary>
    public static string RenderCsv(PlayedGame replay)
    {
        StringBuilder csv = new();
        csv.AppendLine($"Turn,Bot,RemainingMatter,{string.Join(",", LedgerEntries.All.Select(x => x.Name))},PlaneHexagons,Income,{string.Join(",", Enum.GetValues<Unit>().Select(x => $"{x}Count"))},BuildingCount");
        for (int index = 0; index < replay.Turns.Length; index++)
        {
            PlayedTurn turn = replay.Turns[index];
            foreach (int bot in replay.Game.Key.Bots.Places)
            {
                Holdings holdings = turn.Holdings[bot];
                Army army = holdings.Army;
                string units = string.Join(",", Enum.GetValues<Unit>().Select(x => army[x].ToString(CultureInfo.InvariantCulture)));
                csv.AppendLine(CultureInfo.InvariantCulture, $"{turn.Turn},{replay.Game.Key.Bots[bot]},{turn.RemainingMatter},{string.Join(",", LedgerEntries.All.Select(x => x.Value(turn.Ledgers[bot])))},{holdings.PlaneHexagons},{Income(replay, index, bot)},{units},{holdings.Buildings.Sum()}");
            }
        }
        return csv.ToString();
    }

    /// <summary>
    /// The course of the game: every fight and destruction where it happened, and every
    /// <paramref name="every"/> turns and at the end what the bots hold.
    /// </summary>
    public static string RenderCourse(PlayedGame replay, int every)
    {
        StringBuilder text = new();
        PerBot<string> bots = replay.Game.Key.Bots;
        text.AppendLine(CultureInfo.InvariantCulture, $"{replay.Game.Key}");
        for (int index = 0; index < replay.Turns.Length; index++)
        {
            PlayedTurn turn = replay.Turns[index];
            foreach (PlayedFight fight in turn.Fights)
            {
                IEnumerable<string> sides = bots.Places
                    .Where(x => !fight.Armies[x].IsEmpty)
                    .Select(x => $"{bots[x]} {fight.Armies[x].Total} lost {Units(fight.Losses[x])}");
                if (!fight.NeutralArmy.IsEmpty)
                {
                    sides = sides.Append($"neutral {fight.NeutralArmy.Total} lost {Units(fight.NeutralLosses)}");
                }
                text.AppendLine(CultureInfo.InvariantCulture, $"  t{turn.Turn} fight at {fight.Hexagon}: {string.Join(" | ", sides)}");
            }
            foreach (PlayedDestruction destruction in turn.Destructions)
            {
                text.AppendLine(CultureInfo.InvariantCulture, $"  t{turn.Turn} {bots[destruction.Attacker]} destroys {Buildings(destruction.Buildings)} of {bots[destruction.Owner]} at {destruction.Hexagon}");
            }
            if (turn.Turn % every == 0 || turn == replay.Turns[^1])
            {
                text.AppendLine(CultureInfo.InvariantCulture, $"-- turn {turn.Turn}, {turn.RemainingMatter} matter left on the map");
                foreach (int bot in bots.Places)
                {
                    Holdings holdings = turn.Holdings[bot];
                    string armies = string.Join(" ", holdings.Armies.OrderBy(x => x.Key).Select(x => $"{x.Key}:{Units(x.Value)}"));
                    text.AppendLine(CultureInfo.InvariantCulture, $"{bots[bot],-14} matter {turn.Ledgers[bot].OnHand,6}  income {Income(replay, index, bot),5}  planes on {holdings.PlaneHexagons,2}  {Buildings(holdings.Buildings)}");
                    text.AppendLine(CultureInfo.InvariantCulture, $"{"",-14} {armies}");
                }
            }
        }
        return text.ToString();
    }

    /// <summary>
    /// What the bot harvested in the turn that led to the state: the difference of its ledgers.
    /// </summary>
    private static int Income(PlayedGame replay, int index, int bot)
    {
        int harvested = replay.Turns[index].Ledgers[bot].Harvested;
        return index == 0 ? 0 : harvested - replay.Turns[index - 1].Ledgers[bot].Harvested;
    }

    private static string Units(Army army)
    {
        return string.Join(" ", Enum.GetValues<Unit>().Select(x => $"{x} {army[x]}"));
    }

    private static string Buildings(Compound compound)
    {
        return string.Join(" ", Enum.GetValues<Building>().Select(x => $"{x} {compound[x]}"));
    }
}