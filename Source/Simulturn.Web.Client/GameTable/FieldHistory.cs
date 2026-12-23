using System.Collections.Immutable;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Web.Client.Map;

namespace Simulturn.Web.Client.GameTable;

/// <summary>
/// What happened on one field up to a turn of the game. The place of a turn in the list is its
/// number, and its report tells what happened in the turn before it.
/// </summary>
public static class FieldHistory
{
    /// <summary>
    /// The fights on the field that the sheet of the turn can know, the last one first, each with the
    /// turn it was fought in. A turn has at most one fight per field, however many armies meet.
    /// </summary>
    public static ImmutableArray<(int Turn, FightReport Fight)> Fights(IReadOnlyList<TurnResult> turns, int turn, Hexagon hexagon)
    {
        ImmutableArray<(int, FightReport)>.Builder fights = ImmutableArray.CreateBuilder<(int, FightReport)>();
        for (int sheet = turn; sheet > 0; sheet--)
        {
            if (turns[sheet].Report.Fights.TryGetValue(hexagon, out FightReport? fight))
            {
                fights.Add((sheet - 1, fight));
            }
        }
        return fights.ToImmutable();
    }

    /// <summary>
    /// The matter of the field from the start up to the turn as the <c>d</c> of a line. The whole
    /// width is the whole game, the whole height the matter at the start.
    /// </summary>
    public static string MatterLine(IReadOnlyList<TurnResult> turns, int turn, Hexagon hexagon, double width, double height)
    {
        double start = Math.Max(1, turns[0].State.RemainingMatter.GetValueOrDefault(hexagon));
        double lastTurn = Math.Max(1, turns.Count - 1);
        IEnumerable<string> points = Enumerable.Range(0, turn + 1)
            .Select(sheet => new ScreenPoint(
                sheet / lastTurn * width,
                height * (1 - turns[sheet].State.RemainingMatter.GetValueOrDefault(hexagon) / start)))
            .Select(Sketch.Point);
        return "M" + string.Join('L', points);
    }
}
