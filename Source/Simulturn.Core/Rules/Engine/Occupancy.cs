using Simulturn.Core.Rules.Extensions;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Rules.Model.Upgrades;

namespace Simulturn.Core.Rules.Engine;

/// <summary>
/// The occupancy rules: what a pending order keeps busy until it completes. A function gets the
/// values of one hexagon and says what is free; a negative value means the rule is broken.
/// <see cref="StateValidator"/> asks with the state, <see cref="CommandValidator"/> with the state
/// plus the commands, a client with what it wants to order next. None of them compares on its own.
/// </summary>
public static class Occupancy
{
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

    /// <summary>
    /// The space the player of the view has left for the orders of the given turn, if nothing
    /// else changes it: the space of the budget after the commands, plus the space of every
    /// pending construction and every construction of the commands that completes before that
    /// turn. A building gives its space from the turn after it completes (<see cref="Schedule"/>).
    /// The buildings count with the upgrade levels the player has by then: a pending research and a
    /// research of the commands that completes before that turn raises the space of the buildings
    /// that stand, too. Neither later orders nor destructions nor a canceled research are foreseen.
    /// For the current turn it is the space of <see cref="Costs.Budget"/>.
    /// </summary>
    /// <param name="turn">The turn to order in, the current one or later.</param>
    public static int FreeSpace(PlayerGameState view, IReadOnlyDictionary<Hexagon, Command> commands, ushort turn)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(turn, view.Turn);
        GameSettings settings = view.GameSettings;
        Compound completed = view.PlayerState.Constructions
            .Where(x => x.Key.Turn < turn)
            .Select(x => x.Value)
            .Sum();
        foreach (Command command in commands.Values)
        {
            completed += Compound.PerBuilding(building =>
                Schedule.ConstructionCompletion(settings, view.Turn, building) < turn ? command.Construction[building] : 0);
        }
        Compound standing = view.PlayerState.Compounds.Values.Sum();
        int gained = ProvidedSpace(settings, UpgradeLevelsBefore(view, commands, turn), standing + completed)
            - ProvidedSpace(settings, view.PlayerState.UpgradeLevels, standing);
        return Costs.Budget(settings, view.PlayerState, commands).Space + gained;
    }

    /// <summary>
    /// The upgrade levels the player of the view has at the start of the given turn, if no research
    /// is canceled: the levels of now plus every pending research and every research of the
    /// commands that completes before that turn.
    /// </summary>
    private static Dictionary<Upgrade, byte> UpgradeLevelsBefore(PlayerGameState view, IReadOnlyDictionary<Hexagon, Command> commands, ushort turn)
    {
        PlayerState player = view.PlayerState;
        Dictionary<Upgrade, byte> levels = new(player.UpgradeLevels);
        foreach (Research research in player.Researches.Values.Where(x => x.CompletionTurn < turn))
        {
            levels[research.Upgrade] = (byte)(levels.GetValueOrDefault(research.Upgrade) + 1);
        }
        foreach (Upgrade upgrade in commands.Values.Select(x => x.Research).OfType<Upgrade>())
        {
            byte completed = player.UpgradeLevels.GetValueOrDefault(upgrade);
            if (view.GameSettings.NextUpgradeLevel(upgrade, completed) is { } level && Schedule.ResearchCompletion(view.Turn, level) < turn)
            {
                levels[upgrade] = (byte)(completed + 1);
            }
        }
        return levels;
    }
}
