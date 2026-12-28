using System.Collections.Immutable;
using Simulturn.Core.Assessment;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Extensions;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Web.Client.Sheets;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.GameTable;

/// <summary>
/// What the player at the table knows of one field: the content of its slip. A field has at most
/// one army, but the buildings of one player can stand beside the army or the buildings of another,
/// so everything is told per owner.
/// </summary>
/// <param name="StartMatter">The matter the field had at the start; zero for a field that never had any.</param>
public sealed record FieldContents(ImmutableArray<FieldOwner> Owners, int Matter, int StartMatter)
{
    /// <summary>When the field was last seen, null while it is in sight.</summary>
    public Sighting? LastSeen { get; init; }

    /// <summary>When its units were last seen, null while they are in sight or if it is no other turn than <see cref="LastSeen"/>.</summary>
    public Sighting? UnitsLastSeen { get; init; }

    /// <summary>
    /// The most units one type can reach on the field once the trainings are done: the scale the
    /// bars of all types and owners share.
    /// </summary>
    public int MostUnitsOfAType => Owners.SelectMany(owner => Enum.GetValues<Unit>().Select(unit => owner.Units[unit] + owner.UnitsInTraining[unit])).DefaultIfEmpty().Max();

    /// <summary>
    /// The field on a sheet: the guard, then the players in seat order. Of its own things the
    /// player knows everything, of the others what it last saw.
    /// </summary>
    public static FieldContents Of(PlayerSheet sheet, IReadOnlyDictionary<string, PlayerLabel> players, Hexagon hexagon)
    {
        PlayerGameState view = sheet.View;
        Known<int> matter = sheet.Knowledge.Matter(hexagon);
        Known<ImmutableDictionary<string, int>> units = sheet.Knowledge.Units(hexagon);
        ImmutableDictionary<string, Compound> buildings = sheet.Knowledge.Buildings(hexagon).Value;
        HexagonSettings start = view.GameSettings.HexagonSettings[hexagon];
        ImmutableArray<FieldOwner> owners =
        [
            Guard(start.NeutralArmy, units.Value.GetValueOrDefault(Neutral.Id), players[Neutral.Id]),
            .. view.PlayerIds.Select(seat => seat == view.PlayerId
                ? You(view, players[seat], hexagon)
                : new FieldOwner(players[seat])
                {
                    UnitsOfUnknownType = units.Value.GetValueOrDefault(seat),
                    Buildings = buildings.GetValueOrDefault(seat, Compound.Empty)
                })
        ];

        return new FieldContents([.. owners.Where(owner => !owner.IsEmpty)], matter.Value, start.Matter)
        {
            LastSeen = sheet.Age(matter.SeenIn) > 0 ? new Sighting(matter.SeenIn) : null,
            UnitsLastSeen = sheet.Age(units.SeenIn) > 0 && units.SeenIn != matter.SeenIn ? new Sighting(units.SeenIn) : null
        };
    }

    // The settings tell every player what a guard starts with, and it only ever loses units: as
    // long as none is missing, its types are known.
    private static FieldOwner Guard(Army start, int units, PlayerLabel label)
    {
        return units == start.Total
            ? new FieldOwner(label) { Units = start }
            : new FieldOwner(label) { UnitsOfUnknownType = units };
    }

    private static FieldOwner You(PlayerGameState view, PlayerLabel label, Hexagon hexagon)
    {
        GameSettings settings = view.GameSettings;
        PlayerState player = view.PlayerState;
        return new FieldOwner(label)
        {
            Units = player.Armies.GetValueOrDefault(hexagon, Army.Empty),
            Buildings = player.Compounds.GetValueOrDefault(hexagon, Compound.Empty),
            Trainings =
            [
                .. from entry in player.Trainings
                   where entry.Key.Hexagon == hexagon
                   from unit in Enum.GetValues<Unit>()
                   where entry.Value[unit] > 0
                   orderby entry.Key.Turn, unit
                   select Pending(view, unit, entry.Value[unit], entry.Key.Turn, settings.TrainingDuration[unit])
            ],
            Constructions =
            [
                .. from entry in player.Constructions
                   where entry.Key.Hexagon == hexagon
                   from building in Enum.GetValues<Building>()
                   where entry.Value[building] > 0
                   orderby entry.Key.Turn, building
                   select Pending(view, building, entry.Value[building], entry.Key.Turn, settings.ConstructionDuration[building])
            ],
            Research = player.Researches.TryGetValue(hexagon, out Research research)
                ? Pending(view, research.Upgrade, 1, research.CompletionTurn, ResearchDuration(settings, player, research.Upgrade))
                : null
        };
    }

    private static int ResearchDuration(GameSettings settings, PlayerState player, Upgrade upgrade)
    {
        return settings.NextUpgradeLevel(upgrade, player.UpgradeLevels.GetValueOrDefault(upgrade))?.Duration
            ?? throw new InvalidOperationException($"{upgrade} is researched beyond its last level.");
    }

    private static PendingOrder<T> Pending<T>(PlayerGameState view, T type, int count, ushort completionTurn, int duration)
    {
        int left = Schedule.TurnsLeft(view.Turn, completionTurn);
        return new PendingOrder<T>(type, count, view.Turn + left, duration - left, duration);
    }
}

/// <summary>
/// The turn something was last seen in, or null if it was never seen and is known from the start of the map.
/// </summary>
public readonly record struct Sighting(int? Turn);

/// <summary>
/// What one player, or the neutral guard, has on a field. What an opponent has on its way is never seen.
/// </summary>
public sealed record FieldOwner(PlayerLabel Player)
{
    public Army Units { get; init; } = Army.Empty;

    /// <summary>The units that were only counted: the sight tells no types.</summary>
    public int UnitsOfUnknownType { get; init; }

    public Compound Buildings { get; init; } = Compound.Empty;

    /// <summary>The trainings, the next to be done first.</summary>
    public ImmutableArray<PendingOrder<Unit>> Trainings { get; init; } = [];

    /// <summary>The constructions, the next to be done first.</summary>
    public ImmutableArray<PendingOrder<Building>> Constructions { get; init; } = [];

    public PendingOrder<Upgrade>? Research { get; init; }

    public bool IsEmpty => Units.IsEmpty && UnitsOfUnknownType == 0 && Buildings.IsEmpty && Trainings.IsEmpty && Constructions.IsEmpty && Research is null;

    public Army UnitsInTraining => Trainings.Select(training => Army.FromUnit(training.Type, (short)training.Count)).Sum();

    public Compound BuildingsInConstruction => Constructions.Select(construction => Compound.FromBuilding(construction.Type, (short)construction.Count)).Sum();
}

/// <summary>
/// Something ordered that is not there yet.
/// </summary>
/// <param name="ReadyOn">The turn whose sheet is the first to show it as there.</param>
/// <param name="TurnsPassed">How many turns of its duration are over.</param>
/// <param name="Duration">How many turns it takes from its order on.</param>
public sealed record PendingOrder<T>(T Type, int Count, int ReadyOn, int TurnsPassed, int Duration);
