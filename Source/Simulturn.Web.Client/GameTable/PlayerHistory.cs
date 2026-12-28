using System.Collections.Immutable;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Web.Client.GameTable;

/// <summary>
/// How a player fared up to the turn that is looked at, one value per sheet and the start first;
/// nothing after the turn is in here.
/// </summary>
/// <param name="Income">The matter harvested on the way to each sheet, so nothing on the first.</param>
/// <param name="LastTurn">The last turn of the game, for the scale of a line over the whole game.</param>
public sealed record PlayerHistory(ImmutableArray<int> Matter, ImmutableArray<int> Income, ImmutableArray<int> UsedSpace, ImmutableArray<int> AvailableSpace, int LastTurn)
{
    public static PlayerHistory Of(IReadOnlyList<TurnResult> turns, int turn, string playerId)
    {
        ImmutableArray<TurnResult> sheets = [.. turns.Take(turn + 1)];
        ImmutableArray<PlayerState> states = [.. sheets.Select(sheet => sheet.State.PlayerStates[playerId])];
        return new PlayerHistory(
            [.. states.Select(state => state.Matter)],
            [.. sheets.Select(sheet => sheet.Report.Activities.GetValueOrDefault(playerId, PlayerActivityReport.Empty).Incomes.Values.Sum(income => income.Matter))],
            [.. states.Select(state => state.UsedSpace)],
            [.. states.Select(state => state.AvailableSpace)],
            turns.Count - 1);
    }
}
