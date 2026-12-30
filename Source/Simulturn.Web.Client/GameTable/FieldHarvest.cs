using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Web.Client.Sheets;

namespace Simulturn.Web.Client.GameTable;

/// <summary>
/// How many units harvest on a field of yours and how many can at most, so nobody trains dots there
/// that bring nothing. Both numbers come from the engine.
/// </summary>
/// <param name="Harvesters">
/// The units that harvest in the turn of the sheet with the orders on it: one that builds is missing,
/// one that leaves still harvests. After the last turn of a game it is who could.
/// </param>
/// <param name="Capacity">The most that harvest there at the same time.</param>
public sealed record FieldHarvest(int Harvesters, int Capacity)
{
    /// <summary>
    /// The harvest of a field, or null where you have no plane or no matter is left.
    /// </summary>
    public static FieldHarvest? Of(PlayerSheet sheet, Hexagon hexagon)
    {
        PlayerGameState view = sheet.View;
        if (view.PlayerState.Compounds.GetValueOrDefault(hexagon).Plane == 0 || sheet.Knowledge.Matter(hexagon).Value == 0)
        {
            return null;
        }

        // A field that brings nothing is missing in the forecast.
        Army harvesters = Harvest.Forecast(view, sheet.Commands).TryGetValue(hexagon, out IncomeReport? income) ? income.Harvesters : Army.Empty;
        return new FieldHarvest(harvesters.Total, Harvest.Capacity(view.GameSettings, hexagon).Total);
    }
}
