using System.Collections.Immutable;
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
/// entered with <see cref="Moving"/>. Every function gives the sheet as it
/// is afterwards; what the engine refuses leaves it as it was. So the commands on a sheet are valid
/// at any time.
/// </summary>
public static class Ordering
{
    /// <summary>
    /// Why one more of it cannot be ordered on the field, or null if it can. It is the validation of
    /// the commands with that order added, so what is offered is always valid and what is not always
    /// has its reason. Of several reasons it is the one that lasts longest: what the field lacks,
    /// then the space, then the matter.
    /// </summary>
    public static CommandValidation? Refusal(PlayerSheet sheet, Hexagon hexagon, Orderable what)
    {
        IReadOnlyDictionary<Hexagon, Command> commands = what.AddTo(new CommandsBuilder(sheet.Commands), hexagon).Commands;
        return CommandValidator.Validate(sheet.View, commands)
            .Cast<CommandValidation?>()
            .MinBy(refusal => refusal!.Value.Value switch
            {
                InsufficientMatter => 2,
                InsufficientSpace => 1,
                _ => 0
            });
    }

    /// <summary>
    /// Orders one more of it on the field.
    /// </summary>
    public static PlayerSheet Order(PlayerSheet sheet, Hexagon hexagon, Orderable what)
    {
        return sheet.View.Standing.TakesOrders(sheet.View.PlayerId) && Refusal(sheet, hexagon, what) is null
            ? sheet with { Commands = what.AddTo(new CommandsBuilder(sheet.Commands), hexagon).ToImmutable() }
            : sheet;
    }

    /// <summary>
    /// How many of it are ordered on the field.
    /// </summary>
    public static int Ordered(PlayerSheet sheet, Hexagon hexagon, Orderable what)
    {
        return sheet.Commands.TryGetValue(hexagon, out Command? command) ? what.CountIn(command) : 0;
    }

    /// <summary>
    /// Takes one of it back on the field. It only sets free what the order took, so the other orders stay valid.
    /// </summary>
    public static PlayerSheet TakeBack(PlayerSheet sheet, Hexagon hexagon, Orderable what)
    {
        return Ordered(sheet, hexagon, what) > 0
            ? sheet with { Commands = what.TakeBackFrom(new CommandsBuilder(sheet.Commands), hexagon).ToImmutable() }
            : sheet;
    }

    /// <summary>
    /// The next field on which something can still be trained or constructed, or on which units that can
    /// fight stand without an order, in the order of the map and around it once; the field itself if it is
    /// the only one, null if there is none. A field somebody is sent from is done with moving: who stays
    /// there does so on purpose.
    /// </summary>
    /// <param name="after">The field to go on from; without one it is the first of the map.</param>
    public static Hexagon? Next(PlayerSheet sheet, Hexagon? after)
    {
        PossibleOrders possible = Orders.Possible(sheet.View, sheet.Commands);
        ImmutableArray<Hexagon> hexagons = sheet.View.GameSettings.Hexagons;
        int start = after is { } hexagon ? hexagons.IndexOf(hexagon) + 1 : 0;
        return hexagons[start..].Concat(hexagons[..start])
            .Where(candidate => possible.On(candidate) is { } orders &&
                (!orders.Training.IsEmpty || !orders.Construction.IsEmpty || !(orders.Movable with { Dot = 0 }).IsEmpty && !IsMoving(candidate)))
            .Cast<Hexagon?>()
            .FirstOrDefault();

        bool IsMoving(Hexagon candidate) => sheet.Commands.TryGetValue(candidate, out Command? command) && !command.Movements.IsEmpty;
    }
}
