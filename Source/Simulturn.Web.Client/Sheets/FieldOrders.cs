using System.Collections.Immutable;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Extensions;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Web.Client.Sheets;

/// <summary>
/// What the player of a sheet ordered on one field in the turn of the sheet, told like what is
/// already on its way. It is no knowledge of the field, so whoever shows both gets it beside the
/// <see cref="KnownField"/>. The movements are not in it: they belong between two fields.
/// </summary>
public sealed record FieldOrders(ImmutableArray<PendingOrder<Unit>> Trainings, ImmutableArray<PendingOrder<Building>> Constructions, PendingOrder<Upgrade>? Research)
{
    public static FieldOrders None { get; } = new([], [], null);

    /// <summary>
    /// The units an owner gets on the field: what it has in training and, if it is the player who
    /// ordered, what is ordered.
    /// </summary>
    /// <param name="field">The field of the orders.</param>
    public Army UnitsComingTo(KnownField field, FieldOwner owner)
    {
        return field.Viewer.Owns(owner)
            ? owner.UnitsInTraining + Trainings.Select(training => Army.FromUnit(training.Type, (short)training.Count)).Sum()
            : owner.UnitsInTraining;
    }

    /// <summary>
    /// The same for the buildings of an owner.
    /// </summary>
    /// <param name="field">The field of the orders.</param>
    public Compound BuildingsComingTo(KnownField field, FieldOwner owner)
    {
        return field.Viewer.Owns(owner)
            ? owner.BuildingsInConstruction + Constructions.Select(construction => Compound.FromBuilding(construction.Type, (short)construction.Count)).Sum()
            : owner.BuildingsInConstruction;
    }

    public static FieldOrders Of(PlayerSheet sheet, Hexagon hexagon)
    {
        return sheet.Commands.TryGetValue(hexagon, out Command? command) ? Of(sheet.View, command) : None;
    }

    /// <summary>
    /// The orders of every field that has a command.
    /// </summary>
    public static ImmutableDictionary<Hexagon, FieldOrders> All(PlayerSheet sheet)
    {
        return sheet.Commands.ToImmutableDictionary(command => command.Key, command => Of(sheet.View, command.Value));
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
                : null);
    }
}
