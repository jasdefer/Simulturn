using System.Collections.Immutable;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Web.Client.Sheets;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.GameTable;

/// <summary>
/// What the player at the table knows of the past of one field.
/// </summary>
/// <param name="Fights">The fights on the field the player took part in, the last one first.</param>
/// <param name="Matter">The matter of the field as it was known on every sheet, the start first.</param>
public sealed record FieldHistory(ImmutableArray<FieldFight> Fights, ImmutableArray<int> Matter)
{
    /// <param name="sheets">The sheets up to the one that is looked at.</param>
    public static FieldHistory Of(IReadOnlyList<PlayerSheet> sheets, IReadOnlyDictionary<string, PlayerLabel> players, Hexagon hexagon)
    {
        ImmutableArray<FieldFight>.Builder fights = ImmutableArray.CreateBuilder<FieldFight>();
        foreach (PlayerSheet sheet in sheets.Reverse())
        {
            if (sheet.View.Report.Fights.TryGetValue(hexagon, out FightReport? fight))
            {
                fights.Add(new FieldFight(sheet.View.Turn, FightSummary.Of(fight, players)));
            }
        }

        return new FieldHistory(fights.ToImmutable(), [.. sheets.Select(sheet => sheet.Knowledge.Matter(hexagon).Value)]);
    }
}

/// <summary>
/// A fight on a field. A turn has at most one per field, however many armies meet.
/// </summary>
/// <param name="Turn">The turn whose sheet is the first to show the result.</param>
public sealed record FieldFight(int Turn, FightSummary Summary);
