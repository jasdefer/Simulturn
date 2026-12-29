using System.Collections.Immutable;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.Slips;

/// <summary>
/// What one click or one key orders on a field: one unit to train or one building to construct.
/// </summary>
public union Orderable(Unit, Building)
{
    /// <summary>
    /// Everything there is to order: the units, then the buildings, each in the order of its enum.
    /// </summary>
    public static ImmutableArray<Orderable> All { get; } =
        [.. Enum.GetValues<Unit>().Select(unit => (Orderable)unit), .. Enum.GetValues<Building>().Select(building => (Orderable)building)];

    /// <summary>
    /// Adds one of it to the commands of the field.
    /// </summary>
    public CommandsBuilder AddTo(CommandsBuilder commands, Hexagon hexagon) => this switch
    {
        Unit unit => commands.Train(hexagon, Army.FromUnit(unit, 1)),
        Building building => commands.Construct(hexagon, Compound.FromBuilding(building, 1))
    };

    /// <summary>
    /// Takes one of it back out of the commands of the field, which have to order it.
    /// </summary>
    public CommandsBuilder TakeBackFrom(CommandsBuilder commands, Hexagon hexagon) => this switch
    {
        Unit unit => commands.TakeBackTraining(hexagon, Army.FromUnit(unit, 1)),
        Building building => commands.TakeBackConstruction(hexagon, Compound.FromBuilding(building, 1))
    };

    /// <summary>
    /// How many of it the command orders.
    /// </summary>
    public int CountIn(Command command) => this switch
    {
        Unit unit => command.Training[unit],
        Building building => command.Construction[building]
    };

    /// <summary>
    /// How its sign is drawn.
    /// </summary>
    public SignStrokes Strokes => this switch
    {
        Unit unit => SignStrokes.Of(unit),
        Building building => SignStrokes.Of(building)
    };

    public override string ToString() => Value?.ToString() ?? nameof(Orderable);
}
