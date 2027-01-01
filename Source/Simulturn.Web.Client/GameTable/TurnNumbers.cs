using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Web.Client.GameTable;

/// <summary>
/// What a player has in a turn and what the orders given in it do to that: the content of the note
/// beside the pad. Every number comes from the engine.
/// </summary>
/// <param name="NextIncome">The matter the turn brings with these orders: a construction takes a dot off the harvest. Null once the game is over: no turn follows.</param>
/// <param name="UsedSpace">The space taken at the start of the turn, by the units that stand and the ones in training.</param>
/// <param name="OrderedSpace">The space the units ordered in this turn take on top.</param>
public sealed record TurnNumbers(int Turn, int Matter, int MatterAfterOrders, int? NextIncome, int UsedSpace, int OrderedSpace, int AvailableSpace)
{
    public static TurnNumbers Of(PlayerGameState view, IReadOnlyDictionary<Hexagon, Command> commands)
    {
        PlayerState player = view.PlayerState;
        return new TurnNumbers(
            view.Turn,
            player.Matter,
            Costs.Budget(view.GameSettings, player, commands).Matter,
            view.Standing.IsGameOver ? null : Harvest.Forecast(view, commands).Values.Sum(income => income.Matter),
            player.UsedSpace,
            Costs.Of(view.GameSettings, player.UpgradeLevels, commands).Space,
            player.AvailableSpace);
    }
}
