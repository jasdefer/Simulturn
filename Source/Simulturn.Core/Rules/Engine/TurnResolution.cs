using Simulturn.Core.Rules.Extensions;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Rules.Model.Upgrades;

namespace Simulturn.Core.Rules.Engine;

/// <summary>
/// Resolves one turn: a game state plus the commands of all players gives the next game state
/// and the report of what happened. An instance holds the working state of exactly one resolution.
/// </summary>
public sealed class TurnResolution
{
    private readonly GameState _state;
    private readonly GameSettings _settings;
    private readonly Dictionary<string, PlayerStateBuilder> _players;
    private readonly ImmutableDictionary<Hexagon, int>.Builder _remainingMatter;
    private readonly ImmutableDictionary<Hexagon, Army>.Builder _neutralArmies;
    private readonly HashSet<Hexagon> _potentialFightHexagons = [];
    private readonly ImmutableDictionary<Hexagon, FightReport>.Builder _fights = ImmutableDictionary.CreateBuilder<Hexagon, FightReport>();
    private readonly ImmutableArray<DestructionReport>.Builder _destructions = ImmutableArray.CreateBuilder<DestructionReport>();

    private readonly ImmutableHashSet<string>.Builder _defeats = ImmutableHashSet.CreateBuilder<string>();

    private TurnResolution(GameState state)
    {
        _state = state;
        _settings = state.GameSettings;
        _players = state.PlayerStates.ToDictionary(x => x.Key, x => PlayerStateBuilder.FromPlayerState(x.Value));
        _remainingMatter = state.RemainingMatter.ToBuilder();
        _neutralArmies = state.NeutralArmies.ToBuilder();
    }

    /// <summary>
    /// Resolves one turn. The commands of every player must have passed <see cref="CommandValidator.Validate"/>:
    /// the resolution applies them without checking and an invalid command, for example a research
    /// beyond the last level of <see cref="GameSettings.Upgrades"/>, corrupts the state or throws.
    /// </summary>
    public static TurnResult Resolve<TCommands>(GameState state, IReadOnlyDictionary<string, TCommands> commands)
        where TCommands : IReadOnlyDictionary<Hexagon, Command>
    {
        TurnResolution resolution = new(state);
        foreach (string playerId in state.PlayerIds)
        {
            resolution.ResolveOrders(resolution._players[playerId], commands.GetOrDefault(playerId));
        }
        resolution.ResolveFights();
        resolution.DestroyBuildings();
        resolution.CancelResearchesWithoutDot();
        resolution.DefeatPlayers();
        return new TurnResult(resolution.BuildNextState(), resolution.BuildReport());
    }

    private void ResolveOrders(PlayerStateBuilder player, IReadOnlyDictionary<Hexagon, Command> commands)
    {
        CollectIncome(player, commands);
        PayOrders(player, commands);
        ResolveTrainings(player, commands);
        ResolveConstructions(player, commands);
        ResolveResearches(player, commands);
        MoveArmies(player, commands);
    }

    /// <summary>
    /// Every army harvests on its hexagon by the rule of <see cref="Harvest"/>.
    /// </summary>
    private void CollectIncome(PlayerStateBuilder player, IReadOnlyDictionary<Hexagon, Command> commands)
    {
        foreach ((Hexagon hexagon, Army army) in player.Armies)
        {
            Compound startedConstructions = commands.TryGetValue(hexagon, out Command? command) ? command.Construction : Compound.Empty;
            IncomeReport income = Harvest.Of(_settings, hexagon, army, player.Compounds.GetValueOrDefault(hexagon), startedConstructions, _remainingMatter[hexagon]);
            if (income.Matter <= 0)
            {
                continue;
            }
            _remainingMatter[hexagon] -= income.Matter;
            player.Matter += income.Matter;
            player.Report.Incomes.Add(hexagon, income);
        }
    }

    /// <summary>
    /// Pays all orders of the turn at once: the price the command validation checked, by the same call.
    /// The prices of the turn are reported here, the orders where they are queued.
    /// </summary>
    private void PayOrders(PlayerStateBuilder player, IReadOnlyDictionary<Hexagon, Command> commands)
    {
        OrderCost cost = Costs.Of(_settings, player.UpgradeLevels, commands);
        player.Matter -= cost.Matter;
        player.UsedSpace += cost.Space;
        player.Report.TrainingPrices = Costs.TrainingPrices(_settings);
        player.Report.ConstructionPrices = Costs.ConstructionPrices(_settings);
    }

    /// <summary>
    /// Queues the new trainings, then completes the ones due this turn.
    /// </summary>
    private void ResolveTrainings(PlayerStateBuilder player, IReadOnlyDictionary<Hexagon, Command> commands)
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
                ushort completionTurn = Schedule.TrainingCompletion(_settings, _state.Turn, unit);
                player.Trainings.Merge(new TurnHexagon(completionTurn, hexagon), training);
            }
        }
        foreach ((TurnHexagon key, Army training) in player.Trainings.Where(x => x.Key.Turn == _state.Turn).ToList())
        {
            player.Trainings.Remove(key);
            player.Armies.Merge(key.Hexagon, training);
            player.Report.CompletedTrainings.Add(key.Hexagon, training);
            _potentialFightHexagons.Add(key.Hexagon); // The army might be trained on a hexagon with an enemy army
        }
    }

    /// <summary>
    /// Queues the new constructions, then completes the ones due this turn.
    /// </summary>
    private void ResolveConstructions(PlayerStateBuilder player, IReadOnlyDictionary<Hexagon, Command> commands)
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
                ushort completionTurn = Schedule.ConstructionCompletion(_settings, _state.Turn, building);
                player.Constructions.Merge(new TurnHexagon(completionTurn, hexagon), construction);
            }
        }
        foreach ((TurnHexagon key, Compound construction) in player.Constructions.Where(x => x.Key.Turn == _state.Turn).ToList())
        {
            player.Constructions.Remove(key);
            player.Compounds.Merge(key.Hexagon, construction);
            player.Report.CompletedConstructions.Add(key.Hexagon, construction);
            player.AvailableSpace += Occupancy.ProvidedSpace(_settings, player.UpgradeLevels, construction);
        }
    }

    /// <summary>
    /// Queues the new researches, then completes the ones due this turn.
    /// Nothing stacks (one pending research per upgrade), so the next level is the one after the completed ones.
    /// </summary>
    private void ResolveResearches(PlayerStateBuilder player, IReadOnlyDictionary<Hexagon, Command> commands)
    {
        foreach ((Hexagon hexagon, Command command) in commands)
        {
            if (command.Research is not Upgrade upgrade)
            {
                continue;
            }
            byte completedLevels = player.UpgradeLevels.GetValueOrDefault(upgrade);
            UpgradeLevel level = _settings.NextUpgradeLevel(upgrade, completedLevels)
                ?? throw new InvalidOperationException($"{upgrade} has no level after {completedLevels}; the research command was not validated.");
            player.Researches.Add(hexagon, new Research(upgrade, Schedule.ResearchCompletion(_state.Turn, level)));
            player.Report.ResearchOrders.Add(hexagon, new ResearchOrderReport(upgrade, (byte)(completedLevels + 1), level.Cost));
        }
        foreach ((Hexagon hexagon, Research research) in player.Researches.Where(x => x.Value.CompletionTurn == _state.Turn).ToList())
        {
            byte level = (byte)(player.UpgradeLevels.GetValueOrDefault(research.Upgrade) + 1);
            // The buildings the player already has give the space of the new level from now on.
            Compound compounds = player.Compounds.Values.Sum();
            int spaceBefore = Occupancy.ProvidedSpace(_settings, player.UpgradeLevels, compounds);
            player.UpgradeLevels[research.Upgrade] = level;
            player.AvailableSpace += Occupancy.ProvidedSpace(_settings, player.UpgradeLevels, compounds) - spaceBefore;
            player.Researches.Remove(hexagon);
            player.Report.CompletedResearches.Add(hexagon, new ResearchReport(research.Upgrade, level));
        }
    }

    private void MoveArmies(PlayerStateBuilder player, IReadOnlyDictionary<Hexagon, Command> commands)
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
                _potentialFightHexagons.Add(movement.Destination);
            }
        }
    }

    private void ResolveFights()
    {
        foreach (Hexagon hexagon in _potentialFightHexagons)
        {
            Dictionary<string, Combatant> combatants = GetCombatantsOn(hexagon);
            if (combatants.Count < 2)
            {
                continue;
            }
            FightReport fight = Combat.Fight(_settings, combatants);
            _fights.Add(hexagon, fight);
            foreach ((string playerId, Army loss) in fight.Losses)
            {
                if (playerId == Neutral.Id)
                {
                    _neutralArmies.Merge(hexagon, -loss);
                    continue;
                }
                ApplyLosses(_players[playerId], hexagon, loss);
            }
        }
    }

    /// <summary>
    /// The upgrade levels come from the state at the start of the turn: a research completed
    /// this turn counts from the next turn on. A neutral army on the hexagon fights like the
    /// army of a player without upgrades.
    /// </summary>
    private Dictionary<string, Combatant> GetCombatantsOn(Hexagon hexagon)
    {
        Dictionary<string, Combatant> combatants = [];
        foreach (string playerId in _state.PlayerIds)
        {
            if (_players[playerId].Armies.TryGetValue(hexagon, out var army))
            {
                combatants.Add(playerId, new Combatant()
                {
                    Army = army,
                    UpgradeLevels = _state.PlayerStates[playerId].UpgradeLevels
                });
            }
        }
        if (_neutralArmies.TryGetValue(hexagon, out var neutralArmy))
        {
            combatants.Add(Neutral.Id, new Combatant() { Army = neutralArmy });
        }
        return combatants;
    }

    private void ApplyLosses(PlayerStateBuilder player, Hexagon hexagon, Army loss)
    {
        player.Armies.Merge(hexagon, -loss);
        player.UsedSpace -= Costs.Training(_settings, loss).Space;
        if (loss.Dot > 0)
        {
            CancelConstructions(player, hexagon, loss.Dot);
        }
    }

    /// <summary>
    /// Every lost dot stops one construction on the hexagon, the latest completion turn first.
    /// </summary>
    private static void CancelConstructions(PlayerStateBuilder player, Hexagon hexagon, short dotLosses)
    {
        var candidates = player.Constructions
            .Where(x => x.Key.Hexagon == hexagon)
            .OrderByDescending(x => x.Key.Turn)
            .ToList();
        foreach ((TurnHexagon key, Compound construction) in candidates)
        {
            foreach (Building building in EnumValues.Buildings)
            {
                if (dotLosses <= 0)
                {
                    return;
                }
                if (construction[building] <= 0)
                {
                    continue;
                }
                Compound canceled = Compound.FromBuilding(building, Math.Min(construction[building], dotLosses));
                dotLosses -= canceled[building];
                player.Constructions.Merge(key, -canceled);
                player.Report.CanceledConstructions.Merge(hexagon, canceled);
            }
        }
    }

    private void DestroyBuildings()
    {
        foreach (Hexagon hexagon in _state.Hexagons)
        {
            foreach (string attackerId in _state.PlayerIds)
            {
                foreach (string defenderId in _state.PlayerIds)
                {
                    if (attackerId == defenderId)
                    {
                        continue;
                    }
                    PlayerStateBuilder defender = _players[defenderId];
                    if (!_players[attackerId].Armies.TryGetValue(hexagon, out var army) || army.IsEmpty ||
                        !defender.Compounds.TryGetValue(hexagon, out var compound) || compound.IsEmpty)
                    {
                        continue;
                    }
                    Compound destroyedCompound = Destruction.Of(_settings, _players[attackerId].UpgradeLevels, army, compound);
                    if (destroyedCompound.IsEmpty)
                    {
                        continue;
                    }
                    defender.Compounds.Merge(hexagon, -destroyedCompound);
                    defender.AvailableSpace -= Occupancy.ProvidedSpace(_settings, defender.UpgradeLevels, destroyedCompound);
                    _destructions.Add(new DestructionReport(hexagon, attackerId, defenderId, destroyedCompound));
                    CancelTrainings(defender, hexagon, destroyedCompound);
                }
            }
        }
    }

    /// <summary>
    /// Every destroyed building cancels one training that needs it and refunds the space,
    /// the earliest completion turn first.
    /// </summary>
    private void CancelTrainings(PlayerStateBuilder player, Hexagon hexagon, Compound destroyedCompound)
    {
        var candidates = player.Trainings
            .Where(x => x.Key.Hexagon == hexagon)
            .OrderBy(x => x.Key.Turn)
            .ToList();
        foreach (Building building in EnumValues.Buildings)
        {
            short destroyedCount = destroyedCompound[building];
            foreach ((TurnHexagon key, Army training) in candidates)
            {
                foreach (Unit unit in EnumValues.Units)
                {
                    if (destroyedCount <= 0 ||
                        training[unit] <= 0 ||
                        GameSettings.TrainingBuilding(unit) != building)
                    {
                        continue;
                    }
                    short canceledCount = (short)Math.Min(training[unit], destroyedCount);
                    destroyedCount -= canceledCount;
                    Army canceled = Army.FromUnit(unit, canceledCount);
                    player.UsedSpace -= Costs.Training(_settings, canceled).Space;
                    player.Trainings.Merge(key, -canceled);
                    player.Report.CanceledTrainings.Merge(hexagon, canceled);
                }
            }
        }
    }

    /// <summary>
    /// Researches without a dot are canceled, the matter is lost. Checked once all movements and
    /// fights are resolved, so a dot arriving in the same turn keeps the research alive.
    /// </summary>
    private void CancelResearchesWithoutDot()
    {
        foreach (PlayerStateBuilder player in _players.Values)
        {
            foreach ((Hexagon hexagon, Research research) in player.Researches.ToList())
            {
                if (!Occupancy.HoldsResearch(player.Armies.GetValueOrDefault(hexagon)))
                {
                    player.Researches.Remove(hexagon);
                    player.Report.CanceledResearches.Add(hexagon, research.Upgrade);
                }
            }
        }
    }

    /// <summary>
    /// A player without a building and without a pending construction is defeated, see <see cref="Standing"/>.
    /// The pending researches end, the matter is lost. The armies stay where they are.
    /// </summary>
    private void DefeatPlayers()
    {
        foreach ((string playerId, PlayerStateBuilder player) in _players)
        {
            if (!Standing.IsDefeated(player.Compounds, player.Constructions))
            {
                continue;
            }
            foreach ((Hexagon hexagon, Research research) in player.Researches.ToList())
            {
                player.Researches.Remove(hexagon);
                player.Report.CanceledResearches.Add(hexagon, research.Upgrade);
            }
            if (!Standing.IsDefeated(_state.PlayerStates[playerId]))
            {
                _defeats.Add(playerId);
            }
        }
    }

    private GameState BuildNextState()
    {
        if (_state.Turn == ushort.MaxValue)
        {
            throw new InvalidOperationException("Max turn limit reached.");
        }
        ushort nextTurn = (ushort)(1 + _state.Turn);
        var remainingMatter = _remainingMatter.ToImmutableDictionary();
        var playerStates = _players.ToImmutableDictionary(x => x.Key, x => x.Value.ToPlayerState());
        return GameState.FromParts(_settings, nextTurn, playerStates, remainingMatter, _neutralArmies.ToImmutable());
    }

    private TurnReport BuildReport()
    {
        return new TurnReport()
        {
            Activities = _players.ToImmutableDictionary(
                x => x.Key,
                x => x.Value.Report.ToReport(_state.PlayerStates[x.Key].Matter, x.Value.Matter)),
            Fights = _fights.ToImmutable(),
            Destructions = _destructions.ToImmutable(),
            Defeats = _defeats.ToImmutable()
        };
    }
}
