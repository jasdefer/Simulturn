using System.Collections.Immutable;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Web.Client.Sheets;

namespace Simulturn.Web.Client.GameTable;

/// <summary>
/// What is still to do in the open turn. That is a judgement of the table and no rule: what can be
/// ordered the engine says, what of it a player may have forgotten is said here and nowhere else.
/// </summary>
public static class ToDo
{
    /// <summary>
    /// The fields on which something can still be trained or constructed, or on which units that can
    /// fight stand without an order, in the order of the map. A field somebody is sent from is done with
    /// moving: who stays there does so on purpose.
    /// </summary>
    public static ImmutableArray<Hexagon> Fields(PlayerSheet sheet)
    {
        PossibleOrders possible = Orders.Possible(sheet.View, sheet.Commands);
        return
        [
            .. sheet.View.GameSettings.Hexagons.Where(hexagon => possible.On(hexagon) is { } orders &&
                (!orders.Training.IsEmpty || !orders.Construction.IsEmpty || !(orders.Movable with { Dot = 0 }).IsEmpty && !IsMoving(hexagon)))
        ];

        bool IsMoving(Hexagon hexagon) => sheet.Commands.TryGetValue(hexagon, out Command? command) && !command.Movements.IsEmpty;
    }

    /// <summary>
    /// The next field with something to do, around the map once: the field itself if it is the only
    /// one, null if there is none.
    /// </summary>
    /// <param name="after">The field to go on from; without one it is the first of the map.</param>
    public static Hexagon? Next(PlayerSheet sheet, Hexagon? after)
    {
        ImmutableArray<Hexagon> fields = Fields(sheet);
        return fields.Where(hexagon => after is not { } last || hexagon.CompareTo(last) > 0)
            .Concat(fields)
            .Cast<Hexagon?>()
            .FirstOrDefault();
    }
}
