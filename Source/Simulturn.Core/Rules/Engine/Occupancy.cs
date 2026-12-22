using Simulturn.Core.Rules.Extensions;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Rules.Model.Upgrades;

namespace Simulturn.Core.Rules.Engine;

/// <summary>
/// The occupancy rules: what a pending order keeps busy until it completes. A function gets the
/// values of one hexagon and says what is free; a negative value means the rule is broken.
/// <see cref="On(PlayerState, IReadOnlyDictionary{Hexagon, Command}, Hexagon)"/> puts the values of
/// a hexagon together as a <see cref="HexagonOccupancy"/>: <see cref="StateValidator"/> asks with
/// the state, <see cref="CommandValidator"/> and <see cref="Orders"/> with the state plus the
/// commands. None of them compares on its own.
/// </summary>
public static class Occupancy
{
    private static readonly Command _noCommand = new();

    /// <summary>
    /// The number of units of every type the buildings train at the same time: one unit per
    /// building of the type that trains it (<see cref="GameSettings.TrainingBuilding"/>).
    /// </summary>
    public static Army TrainingSlots(Compound compound)
    {
        return Army.PerUnit(unit => compound[GameSettings.TrainingBuilding(unit)]);
    }

    /// <summary>
    /// The number of units of every type that can still be put into training. Every unit in
    /// training keeps its own building busy until it completes.
    /// </summary>
    /// <param name="compound">The buildings of the player on the hexagon.</param>
    /// <param name="trainings">The trainings on the hexagon, whatever their completion turn.</param>
    public static Army FreeTrainingSlots(Compound compound, Army trainings)
    {
        return TrainingSlots(compound) - trainings;
    }

    /// <summary>
    /// The number of dots no construction keeps busy. Every building under construction keeps
    /// its own dot on the hexagon until it completes. A free dot can start a construction; whether
    /// it may leave also depends on a research on the hexagon (<see cref="HoldsResearch"/>).
    /// </summary>
    /// <param name="army">The army of the player on the hexagon.</param>
    /// <param name="constructions">The constructions on the hexagon, whatever their completion turn.</param>
    public static int FreeDots(Army army, Compound constructions)
    {
        return army.Dot - constructions.Sum();
    }

    /// <summary>
    /// Whether the army keeps a research on its hexagon alive: a research needs a dot there
    /// from the turn it is ordered until it completes.
    /// </summary>
    /// <param name="army">The army of the player on the hexagon.</param>
    public static bool HoldsResearch(Army army)
    {
        return army.Dot > 0;
    }

    /// <summary>
    /// The dots the movements of the commands bring to every hexagon. A dot that arrives in a turn
    /// keeps a research alive (<see cref="HoldsResearch"/>), so the last dot may leave when another comes.
    /// </summary>
    internal static Dictionary<Hexagon, int> ArrivingDots(IReadOnlyDictionary<Hexagon, Command> commands)
    {
        Dictionary<Hexagon, int> arrivingDots = [];
        foreach (MovementOrder movement in commands.Values.SelectMany(command => command.Movements))
        {
            arrivingDots[movement.Destination] = arrivingDots.GetValueOrDefault(movement.Destination) + movement.Army.Dot;
        }
        return arrivingDots;
    }

    /// <summary>
    /// What the player has on the hexagon and what the orders keep busy there, with the commands
    /// of the turn. This is the only place that puts the state and the commands of a hexagon
    /// together: <see cref="StateValidator"/> asks without commands, <see cref="CommandValidator"/>
    /// and <see cref="Orders"/> with the commands entered so far.
    /// </summary>
    public static HexagonOccupancy On(PlayerState player, IReadOnlyDictionary<Hexagon, Command> commands, Hexagon hexagon)
    {
        return On(player, commands, hexagon, ArrivingDots(commands));
    }

    /// <summary>
    /// The same for whoever asks many hexagons with the same commands and has counted the
    /// <see cref="ArrivingDots"/> once.
    /// </summary>
    internal static HexagonOccupancy On(PlayerState player, IReadOnlyDictionary<Hexagon, Command> commands, Hexagon hexagon, IReadOnlyDictionary<Hexagon, int> arrivingDots)
    {
        Command command = commands.GetValueOrDefault(hexagon) ?? _noCommand;
        return new HexagonOccupancy(
            Army: player.Armies.GetValueOrDefault(hexagon),
            Departing: command.Movements.Select(x => x.Army).Sum(),
            ArrivingDots: arrivingDots.GetValueOrDefault(hexagon),
            Compound: player.Compounds.GetValueOrDefault(hexagon),
            Trainings: player.Trainings.On(hexagon) + command.Training,
            Constructions: player.Constructions.On(hexagon) + command.Construction,
            Research: command.Research is not null || player.Researches.ContainsKey(hexagon));
    }

    /// <summary>
    /// The number of units of every type that can still be put into training on the hexagon.
    /// </summary>
    public static Army FreeTrainingSlots(HexagonOccupancy occupancy)
    {
        return FreeTrainingSlots(occupancy.Compound, occupancy.Trainings);
    }

    /// <summary>
    /// The number of dots that stay on the hexagon and that no construction keeps busy. A dot
    /// that arrives does not count: the dot that builds stays.
    /// </summary>
    public static int FreeDots(HexagonOccupancy occupancy)
    {
        return FreeDots(occupancy.Staying, occupancy.Constructions);
    }

    /// <summary>
    /// Whether a research on the hexagon stays alive after the movements: a dot that stays or
    /// one that arrives holds it.
    /// </summary>
    public static bool HoldsResearch(HexagonOccupancy occupancy)
    {
        return HoldsResearch(occupancy.Staying + new Army() { Dot = (short)occupancy.ArrivingDots });
    }

    /// <summary>
    /// The number of dots that can still leave the hexagon: every dot that stays so far, except
    /// the dots that build (<see cref="FreeDots(HexagonOccupancy)"/>) and the last dot of a
    /// research. That last dot can leave once another dot is on its way to the hexagon.
    /// </summary>
    public static int MovableDots(HexagonOccupancy occupancy)
    {
        int movableDots = Math.Min(occupancy.Staying.Dot, FreeDots(occupancy));
        while (movableDots > 0 && occupancy.Research &&
            !HoldsResearch(occupancy with { Departing = occupancy.Departing + new Army() { Dot = (short)movableDots } }))
        {
            movableDots--;
        }
        return Math.Max(0, movableDots);
    }

    /// <summary>
    /// The space the buildings give a player for units. Units take it from the moment they are
    /// ordered (<see cref="Costs.Training(GameSettings, Army)"/>). Every <see cref="ProvidedSpaceBonus"/>
    /// of the player adds its space per building.
    /// </summary>
    /// <param name="upgradeLevels">The upgrade levels of the owner of the buildings.</param>
    public static int ProvidedSpace(GameSettings settings, IReadOnlyDictionary<Upgrade, byte> upgradeLevels, Compound compound)
    {
        int space = compound * settings.ProvidedSpace;
        foreach ((_, UpgradeEffect effect) in UpgradeRules.Effects(settings, upgradeLevels))
        {
            if (effect.Value is ProvidedSpaceBonus bonus)
            {
                space += compound * bonus.Space;
            }
        }
        return space;
    }

    /// <summary>
    /// The space all buildings of a player give (<see cref="PlayerState.AvailableSpace"/>). The
    /// state keeps it, but it is never carried on from turn to turn: the start state and every
    /// turn resolution ask here with the buildings and the upgrade levels the player then has.
    /// </summary>
    /// <param name="compounds">The buildings of the player, one entry per hexagon.</param>
    public static int AvailableSpace(GameSettings settings, IReadOnlyDictionary<Upgrade, byte> upgradeLevels, IEnumerable<Compound> compounds)
    {
        return compounds.Sum(compound => ProvidedSpace(settings, upgradeLevels, compound));
    }

    /// <summary>
    /// The space the units of a player take (<see cref="PlayerState.UsedSpace"/>): every unit
    /// that stands and every unit in training. Like <see cref="AvailableSpace"/> it is worked out
    /// anew for every state.
    /// </summary>
    /// <param name="armies">The armies of the player, one entry per hexagon.</param>
    /// <param name="trainings">The pending trainings of the player.</param>
    public static int UsedSpace(GameSettings settings, IEnumerable<Army> armies, IEnumerable<Army> trainings)
    {
        return armies.Concat(trainings).Sum(army => Costs.Training(settings, army).Space);
    }
}
