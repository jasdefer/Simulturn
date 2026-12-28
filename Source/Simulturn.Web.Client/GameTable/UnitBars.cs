using Simulturn.Core.Rules.Model;
using Simulturn.Web.Client.Sheets;

namespace Simulturn.Web.Client.GameTable;

/// <summary>
/// The bars that show how many units of every type an owner has on a field.
/// </summary>
public static class UnitBars
{
    /// <summary>
    /// The most units one type can reach on the field once the trainings are done, the ones ordered
    /// too: the scale the bars of all types and owners share.
    /// </summary>
    public static int Longest(KnownField field, FieldOrders orders)
    {
        return field.Owners
            .SelectMany(owner => Enum.GetValues<Unit>().Select(unit => owner.Units[unit] + orders.UnitsComingTo(field, owner)[unit]))
            .DefaultIfEmpty()
            .Max();
    }
}
