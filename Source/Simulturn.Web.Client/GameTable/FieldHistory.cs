using System.Collections.Immutable;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.GameTable;

/// <summary>
/// What happened on one field up to the turn that is looked at; nothing after it is in here.
/// </summary>
/// <param name="Fights">The fights on the field, the last one first.</param>
/// <param name="Matter">The matter of the field on every sheet, the start first.</param>
/// <param name="LastTurn">The last turn of the game, for the scale of a line over the whole game.</param>
public sealed record FieldHistory(ImmutableArray<FieldFight> Fights, ImmutableArray<int> Matter, int LastTurn)
{
    /// <summary>
    /// The history out of the full states of a game, the start first, so the place of a turn is its number.
    /// </summary>
    public static FieldHistory Of(IReadOnlyList<TurnResult> turns, int turn, IReadOnlyDictionary<string, PlayerLabel> players, Hexagon hexagon)
    {
        ImmutableArray<FieldFight>.Builder fights = ImmutableArray.CreateBuilder<FieldFight>();
        for (int sheet = turn; sheet > 0; sheet--)
        {
            if (turns[sheet].Report.Fights.TryGetValue(hexagon, out FightReport? fight))
            {
                fights.Add(new FieldFight(sheet, FightSummary.Of(fight, players)));
            }
        }

        return new FieldHistory(
            fights.ToImmutable(),
            [.. turns.Take(turn + 1).Select(result => result.State.RemainingMatter.GetValueOrDefault(hexagon))],
            turns.Count - 1);
    }
}

/// <summary>
/// A fight on a field. A turn has at most one per field, however many armies meet.
/// </summary>
/// <param name="Turn">The turn whose sheet is the first to show the result.</param>
public sealed record FieldFight(int Turn, FightSummary Summary);
