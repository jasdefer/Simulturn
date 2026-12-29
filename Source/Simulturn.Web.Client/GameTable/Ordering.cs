using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Rules.Model.State.Validation;
using Simulturn.Web.Client.Sheets;
using Simulturn.Web.Client.Slips;

namespace Simulturn.Web.Client.GameTable;

/// <summary>
/// Entering what is trained and constructed on the sheet of a turn, one at a time; the movements are
/// entered with <see cref="Moving"/>. What comes of it is an <see cref="Entered"/>.
/// </summary>
public static class Ordering
{
    /// <summary>
    /// Orders one more of it on the field.
    /// </summary>
    public static Entered Order(PlayerSheet sheet, Hexagon hexagon, Orderable what)
    {
        return Entered.Try(sheet, what.AddTo(new CommandsBuilder(sheet.Commands), hexagon));
    }

    /// <summary>
    /// Why one more of it cannot be ordered on the field, or null if it can. It is asked by ordering it,
    /// so what is offered is always valid and what is not always has its reason. Ask it only while the
    /// player takes orders: afterwards nothing is refused, and nothing is entered either.
    /// </summary>
    public static CommandValidation? Refusal(PlayerSheet sheet, Hexagon hexagon, Orderable what) => Order(sheet, hexagon, what).Refusal;

    /// <summary>
    /// How many of it are ordered on the field.
    /// </summary>
    public static int Ordered(PlayerSheet sheet, Hexagon hexagon, Orderable what)
    {
        return sheet.Commands.TryGetValue(hexagon, out Command? command) ? what.CountIn(command) : 0;
    }

    /// <summary>
    /// Takes one of it back on the field, if one is ordered.
    /// </summary>
    public static Entered TakeBack(PlayerSheet sheet, Hexagon hexagon, Orderable what)
    {
        return Ordered(sheet, hexagon, what) > 0
            ? Entered.Try(sheet, what.TakeBackFrom(new CommandsBuilder(sheet.Commands), hexagon))
            : Entered.Nothing(sheet);
    }
}
