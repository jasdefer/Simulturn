using System.Collections.Immutable;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Web.Client.Map;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.Slips;

/// <summary>
/// What the pen and the rubber have to do on a page when the orders of a field change
/// (<see cref="OrderPen"/>). It follows from the commands before and after alone, so it is the same
/// whether they were changed with a key, a click or the mouse. Where only the number of an arrow has
/// changed, there is nothing to draw and nothing to rub out: the number is written anew.
/// </summary>
/// <param name="Drawn">What is ordered now, or more of it than before, and the arrows that are new.</param>
/// <param name="Rubbed">The names of what is ordered less than before, and of the arrows that are gone.</param>
public sealed record OrderChanges(ImmutableArray<DrawnOrder> Drawn, ImmutableArray<string> Rubbed)
{
    private static readonly Command _noCommand = new();

    public static OrderChanges On(Hexagon hexagon, IReadOnlyDictionary<Hexagon, Command> before, IReadOnlyDictionary<Hexagon, Command> after)
    {
        Command old = before.GetValueOrDefault(hexagon) ?? _noCommand;
        Command now = after.GetValueOrDefault(hexagon) ?? _noCommand;
        return new OrderChanges(
            [
                .. from what in Orderable.All
                   where what.CountIn(now) > what.CountIn(old)
                   select new DrawnOrder(what.ToString(), what.Strokes),
                .. from destination in NewIn(now, old)
                   let way = new FieldWay(hexagon, destination)
                   select new DrawnOrder(way.Name, EdgeDrawing.ArrowStrokes(way))
            ],
            [
                .. from what in Orderable.All
                   where what.CountIn(now) < what.CountIn(old)
                   select what.ToString(),
                .. from destination in NewIn(old, now)
                   select new FieldWay(hexagon, destination).Name
            ]);
    }

    // Where somebody goes with the one command and nobody with the other.
    private static IEnumerable<Hexagon> NewIn(Command command, Command other)
    {
        return command.Movements.Select(movement => movement.Destination).Except(other.Movements.Select(movement => movement.Destination));
    }
}

/// <summary>
/// An order the pen draws.
/// </summary>
/// <param name="Name">What the page calls it (<c>data-order</c>).</param>
public sealed record DrawnOrder(string Name, SignStrokes Strokes);
