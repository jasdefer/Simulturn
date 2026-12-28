using System.Collections.Immutable;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Web.Client.Sheets;

namespace Simulturn.Web.Client.Test;

/// <summary>
/// The sheets of a player out of turns built by hand, without orders.
/// </summary>
internal static class TestSheets
{
    public static ImmutableArray<PlayerSheet> Of(string playerId, params IEnumerable<TurnResult> turns)
    {
        List<PlayerSheet> sheets = [];
        foreach (TurnResult turn in turns)
        {
            sheets.Add(PlayerSheet.After(sheets.LastOrDefault(), FogOfWar.GetPlayerGameState(turn, playerId), ImmutableDictionary<Hexagon, Command>.Empty));
        }
        return [.. sheets];
    }

    /// <summary>
    /// The last sheet of the states, which have to be in ascending turn order.
    /// </summary>
    public static PlayerSheet Last(string playerId, params IEnumerable<GameState> states)
    {
        return Of(playerId, states.Select(state => new TurnResult(state, TurnReport.Empty)))[^1];
    }
}
