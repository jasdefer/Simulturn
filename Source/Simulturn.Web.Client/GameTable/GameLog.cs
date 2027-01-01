using System.Collections.Immutable;
using Simulturn.Core.Rules.Extensions;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Web.Client.Sheets;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.GameTable;

/// <summary>
/// The log of a game as one player knows it: what happened from turn to turn. Every turn has its place
/// in it, and turns one after the other in which nothing happened share one. The entries lie in the
/// order of the turns.
/// </summary>
public static class GameLog
{
    /// <param name="sheets">The sheets of the game from the start on.</param>
    public static ImmutableArray<LogEntry> Of(IEnumerable<PlayerSheet> sheets, IReadOnlyDictionary<string, PlayerLabel> players)
    {
        List<LogEntry> entries = [];
        foreach (PlayerSheet sheet in sheets)
        {
            LoggedTurn turn = LoggedTurn.Of(sheet, players);
            if (!turn.IsQuiet)
            {
                entries.Add(turn);
            }
            // The start is no turn in which nothing happened.
            else if (entries.Count > 0 && entries[^1] is QuietTurns { First: > 0 } quiet)
            {
                entries[^1] = quiet with { Last = turn.Turn };
            }
            else
            {
                entries.Add(new QuietTurns(turn.Turn, turn.Turn));
            }
        }
        return [.. entries];
    }

    /// <summary>
    /// The entry that tells about a turn of the game.
    /// </summary>
    public static LogEntry At(ImmutableArray<LogEntry> log, int turn) => log.First(entry => entry.Holds(turn));
}

/// <summary>
/// One line of the log.
/// </summary>
public union LogEntry(LoggedTurn, QuietTurns)
{
    /// <summary>
    /// The first turn it tells about. No other entry of the log has it, and it stays while the game goes on.
    /// </summary>
    public int First => this switch
    {
        LoggedTurn turn => turn.Turn,
        QuietTurns quiet => quiet.First
    };

    /// <summary>
    /// The last turn it tells about.
    /// </summary>
    public int Last => this switch
    {
        LoggedTurn turn => turn.Turn,
        QuietTurns quiet => quiet.Last
    };

    public bool Holds(int turn) => First <= turn && turn <= Last;

    public override string ToString() => Value?.ToString() ?? nameof(LogEntry);
}

/// <summary>
/// What happened in one turn, as far as the player knows it: what it harvested and what was finished,
/// and the fields on which something was lost. What was only ordered is not told, and neither is who moved.
/// </summary>
/// <param name="Turn">The turn whose sheet is the first to show the result.</param>
/// <param name="Harvested">The matter that came in on the way to the turn. The income on the note of a turn is the one still to come.</param>
/// <param name="Matter">What the player had at the start of the turn, as on its note.</param>
public sealed record LoggedTurn(
    int Turn,
    int Harvested,
    int Matter,
    Army Trained,
    Compound Built,
    ImmutableArray<Upgrade> Researched,
    ImmutableArray<FieldEvent> Fields,
    ImmutableArray<PlayerLabel> Defeated)
{
    public bool IsQuiet => Harvested == 0 && Trained.IsEmpty && Built.IsEmpty && Researched.IsEmpty && Fields.IsEmpty && Defeated.IsEmpty;

    /// <summary>
    /// The field to look at for what happened, one with a fight before any other, or null if it was on none.
    /// </summary>
    public Hexagon? Field => (Fields.FirstOrDefault(happened => happened.Fight is not null) ?? Fields.FirstOrDefault())?.Hexagon;

    public static LoggedTurn Of(PlayerSheet sheet, IReadOnlyDictionary<string, PlayerLabel> players)
    {
        PlayerTurnReport report = sheet.View.Report;
        PlayerActivityReport activity = report.Activity;
        return new LoggedTurn(
            sheet.View.Turn,
            activity.Incomes.Values.Sum(income => income.Matter),
            sheet.View.PlayerState.Matter,
            activity.CompletedTrainings.Values.Sum(),
            activity.CompletedConstructions.Values.Sum(),
            [.. activity.CompletedResearches.Values.Select(research => research.Upgrade).Order()],
            [.. FieldEvent.All(sheet, players)],
            [.. sheet.View.PlayerIds.Where(report.Defeats.Contains).Select(playerId => players[playerId])]);
    }
}

/// <summary>
/// Turns one after the other in which nothing happened, or a single one.
/// </summary>
public sealed record QuietTurns(int First, int Last);
