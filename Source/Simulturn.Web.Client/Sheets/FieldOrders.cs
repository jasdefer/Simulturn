using System.Collections.Immutable;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Web.Client.Sheets;

/// <summary>
/// What the player of a sheet ordered on one field in the turn of the sheet, told like what is
/// already on its way. It belongs to the <see cref="FieldOwner"/> who ordered.
/// </summary>
/// <param name="Movements">Who leaves the field and where to, one entry per destination.</param>
public sealed record FieldOrders(
    ImmutableArray<PendingOrder<Unit>> Trainings,
    ImmutableArray<PendingOrder<Building>> Constructions,
    PendingOrder<Upgrade>? Research,
    ImmutableArray<MovementOrder> Movements)
{
    public static FieldOrders None { get; } = new([], [], null, []);

    public bool IsEmpty => Trainings.IsEmpty && Constructions.IsEmpty && Research is null && Movements.IsEmpty;

    public static FieldOrders Of(PlayerSheet sheet, Hexagon hexagon)
    {
        return sheet.Commands.TryGetValue(hexagon, out Command? command) ? Of(sheet.View, command) : None;
    }

    private static FieldOrders Of(PlayerGameState view, Command command)
    {
        GameSettings settings = view.GameSettings;
        ushort turn = view.Turn;
        return new FieldOrders(
            [
                .. from unit in Enum.GetValues<Unit>()
                   where command.Training[unit] > 0
                   select PendingOrder.Of(turn, unit, command.Training[unit], Schedule.TrainingCompletion(settings, turn, unit), settings.TrainingDuration[unit])
            ],
            [
                .. from building in Enum.GetValues<Building>()
                   where command.Construction[building] > 0
                   select PendingOrder.Of(turn, building, command.Construction[building], Schedule.ConstructionCompletion(settings, turn, building), settings.ConstructionDuration[building])
            ],
            command.Research is Upgrade upgrade && settings.NextUpgradeLevel(upgrade, view.PlayerState.UpgradeLevels.GetValueOrDefault(upgrade)) is { } level
                ? PendingOrder.Of(turn, upgrade, 1, Schedule.ResearchCompletion(turn, level), level.Duration)
                : null,
            [.. command.Movements.Where(movement => !movement.Army.IsEmpty)]);
    }
}
