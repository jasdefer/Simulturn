using System.Collections.Immutable;
using Simulturn.Web.Client.Sheets;

namespace Simulturn.Web.Client.GameTable;

/// <summary>
/// How the player at the table fared, one value per sheet and the start first.
/// </summary>
/// <param name="Income">The matter that came in on the way to each sheet, so nothing on the first.</param>
public sealed record PlayerHistory(ImmutableArray<int> Matter, ImmutableArray<int> Income, ImmutableArray<int> UsedSpace, ImmutableArray<int> AvailableSpace)
{
    /// <param name="sheets">The sheets up to the one that is looked at.</param>
    public static PlayerHistory Of(IReadOnlyList<PlayerSheet> sheets)
    {
        return new PlayerHistory(
            [.. sheets.Select(sheet => sheet.View.PlayerState.Matter)],
            [.. sheets.Select(sheet => sheet.View.Report.Activity.Incomes.Values.Sum(income => income.Matter))],
            [.. sheets.Select(sheet => sheet.View.PlayerState.UsedSpace)],
            [.. sheets.Select(sheet => sheet.View.PlayerState.AvailableSpace)]);
    }
}
