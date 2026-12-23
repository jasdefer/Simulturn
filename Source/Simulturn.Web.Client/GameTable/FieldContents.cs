using System.Collections.Immutable;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Extensions;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Rules.Model.Upgrades;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.GameTable;

/// <summary>
/// What is on one field and what is on its way there: the content of its slip. A field has at most
/// one army, but the buildings of one player can stand beside the army or the buildings of another,
/// so everything is told per owner.
/// </summary>
/// <param name="StartMatter">The matter the field had at the start; zero for a field that never had any.</param>
public sealed record FieldContents(ImmutableArray<FieldOwner> Owners, int Matter, int StartMatter)
{
    /// <summary>
    /// The most units one type can reach on the field once the trainings are done: the scale the
    /// bars of all types and owners share.
    /// </summary>
    public int MostUnitsOfAType => Owners.SelectMany(owner => Enum.GetValues<Unit>().Select(unit => owner.Units[unit] + owner.UnitsInTraining[unit])).DefaultIfEmpty().Max();

    /// <summary>
    /// The field in a full state: the guard, then the players in seat order.
    /// </summary>
    public static FieldContents Of(GameState state, IReadOnlyDictionary<string, Pen> pens, Hexagon hexagon)
    {
        Army guard = state.NeutralArmies.GetValueOrDefault(hexagon, Army.Empty);
        ImmutableArray<FieldOwner> owners =
        [
            new FieldOwner(OwnerName.Of(state.GameSettings, Neutral.Id), pens[Neutral.Id]) { Units = guard },
            .. state.GameSettings.SeatOrder().Select(seat => Owner(state, seat, pens[seat], hexagon))
        ];

        return new FieldContents(
            [.. owners.Where(owner => !owner.IsEmpty)],
            state.RemainingMatter.GetValueOrDefault(hexagon),
            state.GameSettings.HexagonSettings[hexagon].Matter);
    }

    private static FieldOwner Owner(GameState state, string playerId, Pen pen, Hexagon hexagon)
    {
        GameSettings settings = state.GameSettings;
        PlayerState player = state.PlayerStates[playerId];
        return new FieldOwner(OwnerName.Of(settings, playerId), pen)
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
                   select Pending(state, unit, entry.Value[unit], entry.Key.Turn, settings.TrainingDuration[unit])
            ],
            Constructions =
            [
                .. from entry in player.Constructions
                   where entry.Key.Hexagon == hexagon
                   from building in Enum.GetValues<Building>()
                   where entry.Value[building] > 0
                   orderby entry.Key.Turn, building
                   select Pending(state, building, entry.Value[building], entry.Key.Turn, settings.ConstructionDuration[building])
            ],
            Research = player.Researches.TryGetValue(hexagon, out Research research)
                ? Pending(state, research.Upgrade, 1, research.CompletionTurn, ResearchDuration(settings, player, research.Upgrade))
                : null
        };
    }

    private static int ResearchDuration(GameSettings settings, PlayerState player, Upgrade upgrade)
    {
        return settings.NextUpgradeLevel(upgrade, player.UpgradeLevels.GetValueOrDefault(upgrade))?.Duration
            ?? throw new InvalidOperationException($"{upgrade} is researched beyond its last level.");
    }

    private static PendingOrder<T> Pending<T>(GameState state, T type, int count, ushort completionTurn, int duration)
    {
        int left = Schedule.TurnsLeft(state.Turn, completionTurn);
        return new PendingOrder<T>(type, count, state.Turn + left, duration - left, duration);
    }
}

/// <summary>
/// What one player, or the neutral guard, has on a field.
/// </summary>
public sealed record FieldOwner(string Name, Pen Pen)
{
    public Army Units { get; init; } = Army.Empty;
    public Compound Buildings { get; init; } = Compound.Empty;

    /// <summary>The trainings, the next to be done first.</summary>
    public ImmutableArray<PendingOrder<Unit>> Trainings { get; init; } = [];

    /// <summary>The constructions, the next to be done first.</summary>
    public ImmutableArray<PendingOrder<Building>> Constructions { get; init; } = [];

    public PendingOrder<Upgrade>? Research { get; init; }

    public bool IsEmpty => Units.IsEmpty && Buildings.IsEmpty && Trainings.IsEmpty && Constructions.IsEmpty && Research is null;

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
