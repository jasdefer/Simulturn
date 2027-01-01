using System.Collections.Immutable;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Report;

namespace Simulturn.Web.Client.Sheets;

/// <summary>
/// What happened on one field in one turn and can no longer be seen there, as far as the player knows
/// it: the fight, the destroyed buildings and the orders that stopped. At least one of the three is
/// there. It holds facts only, like <see cref="KnownField"/>.
/// </summary>
/// <param name="Viewer">The player who knows this.</param>
/// <param name="Turn">The turn whose sheet is the first to show the result.</param>
public sealed record FieldEvent(SeatedPlayer Viewer, int Turn, Hexagon Hexagon)
{
    public FightReport? Fight { get; init; }

    public ImmutableArray<DestructionReport> Destructions { get; init; } = [];

    /// <summary>The orders of the viewer that stopped. Nobody learns of the ones of an opponent.</summary>
    public CanceledOrders Canceled { get; init; } = CanceledOrders.None;

    /// <summary>
    /// What happened on the field in the turn before the sheet, or null if nothing did.
    /// </summary>
    public static FieldEvent? Of(PlayerSheet sheet, Hexagon hexagon)
    {
        return All(sheet).FirstOrDefault(happened => happened.Hexagon == hexagon);
    }

    /// <summary>
    /// Everything that happened in the turn before the sheet, sorted by field. Only here stands what of a
    /// report happens on a field. It goes through the report once and does not ask it for every field: the
    /// log does this for every turn of a game, and in the browser that took half a second.
    /// </summary>
    public static ImmutableArray<FieldEvent> All(PlayerSheet sheet)
    {
        PlayerTurnReport report = sheet.View.Report;
        PlayerActivityReport activity = report.Activity;
        Dictionary<Hexagon, FieldEvent> events = [];

        foreach ((Hexagon hexagon, FightReport fight) in report.Fights)
        {
            Add(hexagon, happened => happened with { Fight = fight });
        }
        foreach (DestructionReport destruction in report.Destructions)
        {
            Add(destruction.Hexagon, happened => happened with { Destructions = happened.Destructions.Add(destruction) });
        }
        foreach ((Hexagon hexagon, Army trainings) in activity.CanceledTrainings)
        {
            Add(hexagon, happened => happened with { Canceled = happened.Canceled with { Trainings = trainings } });
        }
        foreach ((Hexagon hexagon, Compound constructions) in activity.CanceledConstructions)
        {
            Add(hexagon, happened => happened with { Canceled = happened.Canceled with { Constructions = constructions } });
        }
        foreach ((Hexagon hexagon, Upgrade research) in activity.CanceledResearches)
        {
            Add(hexagon, happened => happened with { Canceled = happened.Canceled with { Research = research } });
        }
        return [.. events.Values.OrderBy(happened => happened.Hexagon)];

        void Add(Hexagon hexagon, Func<FieldEvent, FieldEvent> tell)
        {
            events[hexagon] = tell(events.GetValueOrDefault(hexagon) ?? new FieldEvent(new SeatedPlayer(sheet.View.PlayerId), sheet.View.Turn, hexagon));
        }
    }
}

/// <summary>
/// The orders of a player that were on their way and never came to be.
/// </summary>
public sealed record CanceledOrders(Army Trainings, Compound Constructions, Upgrade? Research)
{
    public static CanceledOrders None { get; } = new(Army.Empty, Compound.Empty, null);

    public bool IsEmpty => Trainings.IsEmpty && Constructions.IsEmpty && Research is null;
}
