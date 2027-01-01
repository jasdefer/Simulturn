using System.Collections.Immutable;
using Simulturn.Core.Rules.Extensions;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Web.Client.Sheets;

namespace Simulturn.Web.Client.GameTable;

/// <summary>
/// The log of a game as one player knows it: what happened from turn to turn. Every turn has its place
/// in it, and turns one after the other in which nothing happened share one. The entries lie in the
/// order of the turns, the start first.
/// </summary>
public static class GameLog
{
    /// <param name="sheets">The sheets of the game from the start on.</param>
    public static ImmutableArray<LogEntry> Of(IEnumerable<PlayerSheet> sheets)
    {
        List<LogEntry> entries = [new GameStart()];
        foreach (PlayerSheet sheet in sheets.Skip(1))
        {
            LoggedTurn turn = LoggedTurn.Of(sheet);
            if (!turn.IsQuiet)
            {
                entries.Add(turn);
            }
            else if (entries[^1] is QuietTurns quiet)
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
public union LogEntry(GameStart, LoggedTurn, QuietTurns)
{
    /// <summary>
    /// The first turn it tells about. No other entry of the log has it, and it stays while the game goes on.
    /// </summary>
    public int First => this switch
    {
        GameStart => 0,
        LoggedTurn turn => turn.Turn,
        QuietTurns quiet => quiet.First
    };

    /// <summary>
    /// The last turn it tells about.
    /// </summary>
    public int Last => this switch
    {
        GameStart => 0,
        LoggedTurn turn => turn.Turn,
        QuietTurns quiet => quiet.Last
    };

    public bool Holds(int turn) => First <= turn && turn <= Last;

    public override string ToString() => Value?.ToString() ?? nameof(LogEntry);
}

/// <summary>
/// The start of the game. No turn led to it, so nothing can have happened.
/// </summary>
public sealed record GameStart;

/// <summary>
/// What happened in one turn, as far as the player knows it: what came in and what was finished,
/// and the fields on which something was lost. What was only ordered is not told, and neither is who moved.
/// </summary>
/// <param name="Turn">The turn whose sheet is the first to show the result.</param>
/// <param name="Income">The matter that came in on the way to the turn. What the turn itself brings is <see cref="TurnNumbers.NextIncome"/>.</param>
/// <param name="Matter">What the player had at the start of the turn, as on its note.</param>
/// <param name="Defeated">The ids of the players that were defeated.</param>
public sealed record LoggedTurn(
    int Turn,
    int Income,
    int Matter,
    Army Trained,
    Compound Built,
    ImmutableArray<Upgrade> Researched,
    ImmutableArray<FieldEvent> Fields,
    ImmutableArray<string> Defeated)
{
    public bool IsQuiet => Income == 0 && Trained.IsEmpty && Built.IsEmpty && Researched.IsEmpty && Fields.IsEmpty && Defeated.IsEmpty;

    /// <summary>
    /// The field to look at for what happened, one with a fight before any other, or null if it was on none.
    /// </summary>
    public Hexagon? Field => (Fields.FirstOrDefault(happened => happened.Fight is not null) ?? Fields.FirstOrDefault())?.Hexagon;

    public static LoggedTurn Of(PlayerSheet sheet)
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
            FieldEvent.All(sheet),
            [.. sheet.View.PlayerIds.Where(report.Defeats.Contains)]);
    }
}

/// <summary>
/// Turns one after the other in which nothing happened, or a single one.
/// </summary>
public sealed record QuietTurns(int First, int Last);
