using Simulturn.Core.Rules.Extensions;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Rules.Model.Upgrades;

namespace Simulturn.Core.Rules.Engine;

/// <summary>
/// The part of a turn that concerns one player alone: the income, the payment, the orders that
/// are queued and the ones that complete, the movements. It knows no other player, so it needs
/// no game state. <see cref="TurnResolution"/> runs it for every player and then resolves what
/// the players do to each other; <see cref="Outlook"/> runs it for the player of a view to tell
/// what the player holds in a later turn. This is the only place these phases are written.
/// </summary>
internal static class PlayerTurn
{
    /// <param name="turn">The turn that is resolved.</param>
    /// <param name="remainingMatter">The matter every hexagon has left; the income is taken from it.</param>
    /// <param name="entered">Gets every hexagon units of the player come to in this turn, by a training or a movement.</param>
    public static void Resolve(GameSettings settings, ushort turn, PlayerStateBuilder player, IReadOnlyDictionary<Hexagon, Command> commands, IDictionary<Hexagon, int> remainingMatter, ISet<Hexagon> entered)
    {
        CollectIncome(settings, player, commands, remainingMatter);
        PayOrders(settings, player, commands);
        ResolveTrainings(settings, turn, player, commands, entered);
        ResolveConstructions(settings, turn, player, commands);
        ResolveResearches(settings, turn, player, commands);
        MoveArmies(player, commands, entered);
    }

    /// <summary>
    /// Every army harvests on its hexagon by the rule of <see cref="Harvest"/>.
    /// </summary>
    public static void CollectIncome(GameSettings settings, PlayerStateBuilder player, IReadOnlyDictionary<Hexagon, Command> commands, IDictionary<Hexagon, int> remainingMatter)
    {
        foreach ((Hexagon hexagon, Army army) in player.Armies)
        {
            Compound startedConstructions = commands.TryGetValue(hexagon, out Command? command) ? command.Construction : Compound.Empty;
            IncomeReport income = Harvest.Of(settings, hexagon, army, player.Compounds.GetValueOrDefault(hexagon), startedConstructions, remainingMatter[hexagon]);
            if (income.Matter <= 0)
            {
                continue;
            }
            remainingMatter[hexagon] -= income.Matter;
            player.Matter += income.Matter;
            player.Report.Incomes.Add(hexagon, income);
        }
    }

    /// <summary>
    /// Pays all orders of the turn at once: the price the command validation checked, by the same call.
    /// The prices of the turn are reported here, the orders where they are queued.
    /// </summary>
    private static void PayOrders(GameSettings settings, PlayerStateBuilder player, IReadOnlyDictionary<Hexagon, Command> commands)
    {
        OrderCost cost = Costs.Of(settings, player.UpgradeLevels, commands);
        player.Matter -= cost.Matter;
        player.Report.TrainingPrices = Costs.TrainingPrices(settings);
        player.Report.ConstructionPrices = Costs.ConstructionPrices(settings);
    }

    /// <summary>
    /// Queues the new trainings, then completes the ones due this turn.
    /// </summary>
    private static void ResolveTrainings(GameSettings settings, ushort turn, PlayerStateBuilder player, IReadOnlyDictionary<Hexagon, Command> commands, ISet<Hexagon> entered)
    {
        foreach ((Hexagon hexagon, Command command) in commands)
        {
            if (!command.Training.IsEmpty)
            {
                player.Report.TrainingOrders.Add(hexagon, command.Training);
            }
            foreach (Unit unit in EnumValues.Units)
            {
                if (command.Training[unit] <= 0)
                {
                    continue;
                }
                Army training = Army.FromUnit(unit, command.Training[unit]);
                ushort completionTurn = Schedule.TrainingCompletion(settings, turn, unit);
                player.Trainings.Merge(new TurnHexagon(completionTurn, hexagon), training);
            }
        }
        foreach ((TurnHexagon key, Army training) in player.Trainings.Where(x => x.Key.Turn == turn).ToList())
        {
            player.Trainings.Remove(key);
            player.Armies.Merge(key.Hexagon, training);
            player.Report.CompletedTrainings.Add(key.Hexagon, training);
            entered.Add(key.Hexagon); // The army might be trained on a hexagon with an enemy army
        }
    }

    /// <summary>
    /// Queues the new constructions, then completes the ones due this turn.
    /// </summary>
    private static void ResolveConstructions(GameSettings settings, ushort turn, PlayerStateBuilder player, IReadOnlyDictionary<Hexagon, Command> commands)
    {
        foreach ((Hexagon hexagon, Command command) in commands)
        {
            if (!command.Construction.IsEmpty)
            {
                player.Report.ConstructionOrders.Add(hexagon, command.Construction);
            }
            foreach (Building building in EnumValues.Buildings)
            {
                if (command.Construction[building] <= 0)
                {
                    continue;
                }
                Compound construction = Compound.FromBuilding(building, command.Construction[building]);
                ushort completionTurn = Schedule.ConstructionCompletion(settings, turn, building);
                player.Constructions.Merge(new TurnHexagon(completionTurn, hexagon), construction);
            }
        }
        foreach ((TurnHexagon key, Compound construction) in player.Constructions.Where(x => x.Key.Turn == turn).ToList())
        {
            player.Constructions.Remove(key);
            player.Compounds.Merge(key.Hexagon, construction);
            player.Report.CompletedConstructions.Add(key.Hexagon, construction);
        }
    }

    /// <summary>
    /// Queues the new researches, then completes the ones due this turn.
    /// Nothing stacks (one pending research per upgrade), so the next level is the one after the completed ones.
    /// </summary>
    private static void ResolveResearches(GameSettings settings, ushort turn, PlayerStateBuilder player, IReadOnlyDictionary<Hexagon, Command> commands)
    {
        foreach ((Hexagon hexagon, Command command) in commands)
        {
            if (command.Research is not Upgrade upgrade)
            {
                continue;
            }
            byte completedLevels = player.UpgradeLevels.GetValueOrDefault(upgrade);
            UpgradeLevel level = settings.NextUpgradeLevel(upgrade, completedLevels)
                ?? throw new InvalidOperationException($"{upgrade} has no level after {completedLevels}; the research command was not validated.");
            player.Researches.Add(hexagon, new Research(upgrade, Schedule.ResearchCompletion(turn, level)));
            player.Report.ResearchOrders.Add(hexagon, new ResearchOrderReport(upgrade, (byte)(completedLevels + 1), level.Cost));
        }
        foreach ((Hexagon hexagon, Research research) in player.Researches.Where(x => x.Value.CompletionTurn == turn).ToList())
        {
            byte level = (byte)(player.UpgradeLevels.GetValueOrDefault(research.Upgrade) + 1);
            player.UpgradeLevels[research.Upgrade] = level;
            player.Researches.Remove(hexagon);
            player.Report.CompletedResearches.Add(hexagon, new ResearchReport(research.Upgrade, level));
        }
    }

    private static void MoveArmies(PlayerStateBuilder player, IReadOnlyDictionary<Hexagon, Command> commands, ISet<Hexagon> entered)
    {
        foreach ((Hexagon hexagon, Command command) in commands)
        {
            foreach (MovementOrder movement in command.Movements)
            {
                if (movement.Army.IsEmpty)
                {
                    continue;
                }
                player.Armies.Merge(hexagon, -movement.Army);
                player.Armies.Merge(movement.Destination, movement.Army);
                player.Report.Movements.Add(new MovementReport(hexagon, movement.Destination, movement.Army));
                entered.Add(movement.Destination);
            }
        }
    }
}
