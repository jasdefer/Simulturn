using System.Collections.Immutable;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Extensions;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State.Validation;
using Simulturn.Web.Client.Map;
using Simulturn.Web.Client.Sheets;

namespace Simulturn.Web.Client.GameTable;

/// <summary>
/// Entering the movements of a turn on its sheet, as <see cref="Ordering"/> enters what is trained and
/// constructed. The army of a field is one arrow: a direction sends everybody who can fight and leaves
/// the dots, another direction turns the arrow. What the engine refuses leaves the sheet as it was, so
/// the commands on it are valid at any time.
/// </summary>
public static class Moving
{
    /// <summary>
    /// Sends the units of a field to a destination. The first of these that applies:
    /// everybody who can fight and stands there goes, along with who goes there already;
    /// a dot goes, if an arrow leads there already or nobody goes yet, so a field of dots sends one;
    /// the arrow of the field turns there, if it has several the last one with somebody who can fight.
    /// </summary>
    public static Moved Send(PlayerSheet sheet, Hexagon origin, Hexagon destination)
    {
        ImmutableArray<MovementOrder> arrows = Arrows(sheet, origin);
        Army standing = Standing(sheet, origin, arrows);
        Army fighters = Fighters(standing);
        if (!fighters.IsEmpty)
        {
            return Enter(sheet, new CommandsBuilder(sheet.Commands).Move(origin, destination, fighters));
        }
        if (arrows.IsEmpty || arrows.Any(arrow => arrow.Destination == destination))
        {
            return standing.Dot > 0
                ? Enter(sheet, new CommandsBuilder(sheet.Commands).Move(origin, destination, Army.FromUnit(Unit.Dot, 1)))
                : new Moved(sheet, null);
        }

        MovementOrder turned = arrows.LastOrDefault(arrow => !Fighters(arrow.Army).IsEmpty) ?? arrows[^1];
        return Enter(sheet, new CommandsBuilder(sheet.Commands).TakeBackMovement(origin, turned.Destination, turned.Army).Move(origin, destination, turned.Army));
    }

    /// <summary>
    /// Sends the units of one type, and of the dots a single one. If none of them stands there any
    /// more, the ones of the last arrow that has some go there instead.
    /// </summary>
    public static Moved Send(PlayerSheet sheet, Hexagon origin, Hexagon destination, Unit unit)
    {
        ImmutableArray<MovementOrder> arrows = Arrows(sheet, origin);
        short standing = Standing(sheet, origin, arrows)[unit];
        return standing > 0
            ? Enter(sheet, new CommandsBuilder(sheet.Commands).Move(origin, destination, Some(standing)))
            : arrows.LastOrDefault(arrow => arrow.Destination != destination && arrow.Army[unit] > 0) is { } arrow
                ? Enter(sheet, new CommandsBuilder(sheet.Commands).TakeBackMovement(origin, arrow.Destination, Some(arrow.Army[unit])).Move(origin, destination, Some(arrow.Army[unit])))
                : new Moved(sheet, null);

        Army Some(short count) => Army.FromUnit(unit, unit == Unit.Dot ? (short)1 : count);
    }

    /// <summary>
    /// Brings one more unit of a type to a destination: one that stands, else one of the last other
    /// arrow that has some.
    /// </summary>
    /// <param name="destination">Null to have one more stay on the field.</param>
    public static Moved Bring(PlayerSheet sheet, Hexagon origin, Unit unit, Hexagon? destination)
    {
        ImmutableArray<MovementOrder> arrows = Arrows(sheet, origin);
        Army one = Army.FromUnit(unit, 1);
        CommandsBuilder commands = new(sheet.Commands);
        if (destination is null || Standing(sheet, origin, arrows)[unit] == 0)
        {
            if (arrows.LastOrDefault(arrow => arrow.Destination != destination && arrow.Army[unit] > 0) is not { } arrow)
            {
                return new Moved(sheet, null);
            }
            commands.TakeBackMovement(origin, arrow.Destination, one);
        }
        return Enter(sheet, destination is { } there ? commands.Move(origin, there, one) : commands);
    }

    /// <summary>
    /// Takes the whole arrow back, if there is one. It can be refused: a dot on its way to a research
    /// may be the one that lets the last dot leave there.
    /// </summary>
    public static Moved TakeBack(PlayerSheet sheet, Hexagon origin, Hexagon destination)
    {
        return Arrows(sheet, origin).FirstOrDefault(arrow => arrow.Destination == destination) is { } taken
            ? Enter(sheet, new CommandsBuilder(sheet.Commands).TakeBackMovement(origin, destination, taken.Army))
            : new Moved(sheet, null);
    }

    /// <summary>
    /// The fields to which the units of a field can be sent now, the whole army or only a type, sorted.
    /// </summary>
    public static ImmutableArray<Hexagon> Destinations(PlayerSheet sheet, Hexagon origin, Unit? only = null)
    {
        Army army = sheet.View.PlayerState.Armies.GetValueOrDefault(origin, Army.Empty);
        return
        [
            .. Movement.Destinations(sheet.View.GameSettings, origin, army).Keys
                .Where(destination => !ReferenceEquals(Pull(sheet, new FieldPull(origin, destination, only)).Sheet, sheet))
                .Order()
        ];
    }

    /// <summary>
    /// What comes of pulling the army of a field, or one type of it, to another field.
    /// </summary>
    public static Moved Pull(PlayerSheet sheet, FieldPull pull)
    {
        return pull.Only is { } unit ? Send(sheet, pull.From, pull.To, unit) : Send(sheet, pull.From, pull.To);
    }

    /// <summary>
    /// The tips on the edge of a field: one to every neighbor its units can be sent to, but where an
    /// arrow leads already.
    /// </summary>
    public static ImmutableArray<MapTip> Tips(PlayerSheet sheet, Hexagon hexagon)
    {
        ImmutableArray<MovementOrder> arrows = Arrows(sheet, hexagon);
        ImmutableArray<Hexagon> destinations = Destinations(sheet, hexagon);
        return
        [
            .. from place in MoveKeys.Around(hexagon)
               where destinations.Contains(place.Neighbor) && !arrows.Any(arrow => arrow.Destination == place.Neighbor)
               select new MapTip(place.Neighbor, place.Key)
        ];
    }

    /// <summary>
    /// Why the units stay where they are, in words.
    /// </summary>
    public static string Sentence(CommandValidation refusal) => refusal switch
    {
        MovementLeavesConstructionWithoutDot => "The dots left here build",
        MovementLeavesResearchWithoutDot => "A research needs its last dot",
        MovementDestinationOffMap => "No field there",
        MovementExceedsRange => "Too far for one turn",
        _ => throw new InvalidOperationException($"No movement entered here is refused with {refusal}.")
    };

    private static ImmutableArray<MovementOrder> Arrows(PlayerSheet sheet, Hexagon origin)
    {
        return sheet.Commands.TryGetValue(origin, out Command? command) ? command.Movements : [];
    }

    private static Army Standing(PlayerSheet sheet, Hexagon origin, ImmutableArray<MovementOrder> arrows)
    {
        return sheet.View.PlayerState.Armies.GetValueOrDefault(origin, Army.Empty) - arrows.Select(arrow => arrow.Army).Sum();
    }

    private static Army Fighters(Army army) => army with { Dot = 0 };

    private static Moved Enter(PlayerSheet sheet, CommandsBuilder commands)
    {
        if (!sheet.View.Standing.TakesOrders(sheet.View.PlayerId))
        {
            return new Moved(sheet, null);
        }

        CommandValidation? refusal = CommandValidator.Validate(sheet.View, commands.Commands).Cast<CommandValidation?>().FirstOrDefault();
        return refusal is null ? new Moved(sheet with { Commands = commands.ToImmutable() }, null) : new Moved(sheet, refusal);
    }
}

/// <summary>
/// What came of changing a movement.
/// </summary>
/// <param name="Sheet">The sheet as it is now: the same one if nothing has changed.</param>
/// <param name="Refusal">Why nothing has changed, if the engine refused it; null too where there was nothing to change.</param>
public readonly record struct Moved(PlayerSheet Sheet, CommandValidation? Refusal);
