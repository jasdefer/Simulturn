using System.Collections.Immutable;
using Simulturn.Core.Assessment;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Extensions;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Web.Client.Sheets;

/// <summary>
/// What is known of one field in one turn: who has what on it, its matter, how current that is, and
/// what happened there. The views of the map and the slip of a field all read it, so they never tell
/// two different things. It holds facts only; how one looks (a name, a pen, which number a field
/// shows) is up to whoever draws it.
/// </summary>
/// <param name="Owners">
/// Everybody with something on the field: the guard, then the players in seat order. A field has
/// at most one army, but the buildings of one player can stand beside the army or the buildings of
/// another, so everything is told per owner.
/// </param>
/// <param name="StartMatter">The matter the field had at the start; zero for a field that never had any.</param>
/// <param name="Seen">How current the matter and the buildings are.</param>
/// <param name="UnitsSeen">How current the units are: they are seen less far than the rest.</param>
/// <param name="Viewer">Who knows this of the field.</param>
public sealed record KnownField(Hexagon Hexagon, ImmutableArray<FieldOwner> Owners, int Matter, int StartMatter, Sight Seen, Sight UnitsSeen, Viewer Viewer)
{
    /// <summary>
    /// How much of the field is seen. The units are seen less far than the rest, so whoever sees them sees everything.
    /// </summary>
    public SightLevel SightLevel => (UnitsSeen, Seen) switch
    {
        (InSight, _) => SightLevel.Full,
        (_, InSight) => SightLevel.Half,
        (_, SeenBefore) => SightLevel.Before,
        (_, NeverSeen) => SightLevel.Never
    };

    /// <summary>
    /// What happened there in the turn before, or null if nothing did. A full state does not tell it: it holds no report.
    /// </summary>
    public FieldEvent? Happened { get; init; }

    /// <summary>
    /// Whoever stands there, of several the one with the most units, or null where nobody is known to. What an
    /// opponent started with counts on the first sheet alone, until it is seen: later it would pass for a memory.
    /// </summary>
    public FieldOwner? Occupant => Most(owner => owner.UnitsAreFromTheStart ? 0 : owner.UnitCount);

    /// <summary>
    /// Whoever built there: the one with the most buildings, or where none is finished the most under construction.
    /// </summary>
    public FieldOwner? Builder => Most(owner => owner.Buildings.Sum()) ?? Most(owner => owner.BuildingsInConstruction.Sum());

    /// <summary>
    /// Whoever holds the field, with units or else with buildings.
    /// </summary>
    public FieldOwner? Holder => Occupant ?? Builder;

    /// <summary>
    /// The whole map as the player of the sheet knows it, sorted by hexagon.
    /// </summary>
    public static ImmutableArray<KnownField> All(PlayerSheet sheet)
    {
        return [.. sheet.View.GameSettings.Hexagons.Select(hexagon => Of(sheet, hexagon))];
    }

    /// <summary>
    /// The whole map of a full state, for a watcher, sorted by hexagon.
    /// </summary>
    public static ImmutableArray<KnownField> All(GameState state)
    {
        return [.. state.Hexagons.Select(hexagon => Of(state, hexagon))];
    }

    /// <summary>
    /// The field as the player of the sheet knows it. Its own things it knows entirely, what it
    /// ordered in the turn too, of the others it knows what it last saw.
    /// </summary>
    public static KnownField Of(PlayerSheet sheet, Hexagon hexagon)
    {
        PlayerGameState view = sheet.View;
        Known<int> matter = sheet.Knowledge.Matter(hexagon);
        Known<ImmutableDictionary<string, int>> units = sheet.Knowledge.Units(hexagon);
        ImmutableDictionary<string, Compound> buildings = sheet.Knowledge.Buildings(hexagon).Value;
        HexagonSettings start = view.GameSettings.HexagonSettings[hexagon];
        return new KnownField(
            hexagon,
            Present(
            [
                Guard(start.NeutralArmy, units.Value.GetValueOrDefault(Neutral.Id)),
                .. view.PlayerIds.Select(playerId => playerId == view.PlayerId
                    ? Everything(view.GameSettings, view.Turn, playerId, view.PlayerState, hexagon, FieldOrders.Of(sheet, hexagon), matter.Value)
                    : new FieldOwner(playerId)
                    {
                        UnitsOfUnknownType = units.Value.GetValueOrDefault(playerId),
                        UnitsAreFromTheStart = units.SeenIn is null && view.Turn > 0,
                        Buildings = buildings.GetValueOrDefault(playerId, Compound.Empty)
                    })
            ]),
            matter.Value,
            start.Matter,
            Sight.Of(matter, view.Turn),
            Sight.Of(units, view.Turn),
            new SeatedPlayer(view.PlayerId))
        {
            Happened = FieldEvent.Of(sheet, hexagon)
        };
    }

    /// <summary>
    /// The field of a full state, for a watcher: everything of everybody, and all of it in sight.
    /// A state holds no orders of its turn, so nobody has any.
    /// </summary>
    public static KnownField Of(GameState state, Hexagon hexagon)
    {
        int matter = state.RemainingMatter.GetValueOrDefault(hexagon);
        return new KnownField(
            hexagon,
            Present(
            [
                new FieldOwner(Neutral.Id) { Units = state.NeutralArmies.GetValueOrDefault(hexagon, Army.Empty) },
                .. state.PlayerIds.Select(playerId => Everything(state.GameSettings, state.Turn, playerId, state.PlayerStates[playerId], hexagon, FieldOrders.None, matter))
            ]),
            matter,
            state.GameSettings.HexagonSettings[hexagon].Matter,
            new InSight(),
            new InSight(),
            new Watcher());
    }

    /// <summary>
    /// The owner with the most of something, or null if nobody has any.
    /// </summary>
    public FieldOwner? Most(Func<FieldOwner, int> count)
    {
        return Owners.Where(owner => count(owner) > 0).MaxBy(count);
    }

    private static ImmutableArray<FieldOwner> Present(IEnumerable<FieldOwner> owners) => [.. owners.Where(owner => !owner.IsEmpty)];

    // The settings tell every player what a guard starts with, and it only ever loses units: as
    // long as none is missing, its types are known.
    private static FieldOwner Guard(Army start, int units)
    {
        return units == start.Total
            ? new FieldOwner(Neutral.Id) { Units = start }
            : new FieldOwner(Neutral.Id) { UnitsOfUnknownType = units };
    }

    private static FieldOwner Everything(GameSettings settings, ushort turn, string playerId, PlayerState player, Hexagon hexagon, FieldOrders orders, int matter)
    {
        FieldOwner owner = new(playerId)
        {
            Units = player.Armies.GetValueOrDefault(hexagon, Army.Empty),
            Buildings = player.Compounds.GetValueOrDefault(hexagon, Compound.Empty),
            Trainings =
            [
                .. from entry in player.Trainings
                   where entry.Key.Hexagon == hexagon
                   from unit in entry.Value.UnitTypes
                   orderby entry.Key.Turn, unit
                   select PendingOrder.Of(turn, unit, entry.Value[unit], entry.Key.Turn, settings.TrainingDuration[unit])
            ],
            Constructions =
            [
                .. from entry in player.Constructions
                   where entry.Key.Hexagon == hexagon
                   from building in entry.Value.BuildingTypes
                   orderby entry.Key.Turn, building
                   select PendingOrder.Of(turn, building, entry.Value[building], entry.Key.Turn, settings.ConstructionDuration[building])
            ],
            Research = player.Researches.TryGetValue(hexagon, out Research research)
                ? PendingOrder.Of(turn, research.Upgrade, 1, research.CompletionTurn, ResearchDuration(settings, player, research.Upgrade))
                : null,
            Orders = orders
        };
        return owner with { Harvest = FieldHarvest.Of(settings, hexagon, owner, matter) };
    }

    private static int ResearchDuration(GameSettings settings, PlayerState player, Upgrade upgrade)
    {
        return settings.NextUpgradeLevel(upgrade, player.UpgradeLevels.GetValueOrDefault(upgrade))?.Duration
            ?? throw new InvalidOperationException($"{upgrade} is researched beyond its last level.");
    }
}

/// <summary>
/// What one player, or the guard under <see cref="Neutral.Id"/>, is known to have on a field. What
/// an opponent has on its way is never seen.
/// </summary>
public sealed record FieldOwner(string PlayerId)
{
    public Army Units { get; init; } = Army.Empty;

    /// <summary>The units that were only counted: the sight tells no types.</summary>
    public int UnitsOfUnknownType { get; init; }

    /// <summary>
    /// Whether the number of units is only what an opponent started with, turns ago, and nobody has ever
    /// seen them: it is no memory, they can have moved or grown since. A guard does neither.
    /// </summary>
    public bool UnitsAreFromTheStart { get; init; }

    public Compound Buildings { get; init; } = Compound.Empty;

    /// <summary>The trainings, the next to be done first.</summary>
    public ImmutableArray<PendingOrder<Unit>> Trainings { get; init; } = [];

    /// <summary>The constructions, the next to be done first.</summary>
    public ImmutableArray<PendingOrder<Building>> Constructions { get; init; } = [];

    public PendingOrder<Upgrade>? Research { get; init; }

    /// <summary>
    /// What the owner ordered there in this turn. Only the player of a sheet has any: what an
    /// opponent orders is never known.
    /// </summary>
    public FieldOrders Orders { get; init; } = FieldOrders.None;

    /// <summary>
    /// Who of the owner harvests there, or null where it cannot. Never known of an opponent: its units are only counted.
    /// </summary>
    public FieldHarvest? Harvest { get; init; }

    public bool IsEmpty => UnitCount == 0 && Buildings.IsEmpty && Trainings.IsEmpty && Constructions.IsEmpty && Research is null && Orders.IsEmpty;

    /// <summary>All units that stand there, whether their types are known or not.</summary>
    public int UnitCount => Units.Total + UnitsOfUnknownType;

    public Army UnitsInTraining => Total(Trainings);

    public Compound BuildingsInConstruction => Total(Constructions);

    /// <summary>The units the owner gets there: in training or ordered.</summary>
    public Army UnitsComing => UnitsInTraining + Total(Orders.Trainings);

    /// <summary>The units that leave with the orders of this turn. They stand there until it is over.</summary>
    public Army UnitsLeaving => Orders.Movements.Select(movement => movement.Army).Sum();

    public Compound BuildingsOrdered => Total(Orders.Constructions);

    /// <summary>The buildings the owner gets there: under construction or ordered.</summary>
    public Compound BuildingsComing => BuildingsInConstruction + BuildingsOrdered;

    private static Army Total(ImmutableArray<PendingOrder<Unit>> trainings)
    {
        return trainings.Select(training => Army.FromUnit(training.Type, (short)training.Count)).Sum();
    }

    private static Compound Total(ImmutableArray<PendingOrder<Building>> constructions)
    {
        return constructions.Select(construction => Compound.FromBuilding(construction.Type, (short)construction.Count)).Sum();
    }
}

/// <summary>
/// Something ordered that is not there yet.
/// </summary>
/// <param name="ReadyOn">The turn whose sheet is the first to show it as there.</param>
/// <param name="TurnsPassed">How many turns of its duration are over.</param>
/// <param name="Duration">How many turns it takes from its order on.</param>
public sealed record PendingOrder<T>(T Type, int Count, int ReadyOn, int TurnsPassed, int Duration);

internal static class PendingOrder
{
    /// <param name="turn">The turn it is looked at.</param>
    /// <param name="completionTurn">The last turn of its duration.</param>
    public static PendingOrder<T> Of<T>(ushort turn, T type, int count, ushort completionTurn, int duration)
    {
        int left = Schedule.TurnsLeft(turn, completionTurn);
        return new PendingOrder<T>(type, count, turn + left, duration - left, duration);
    }
}
