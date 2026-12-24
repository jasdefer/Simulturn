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
            PlayerTurn.Resolve(state.GameSettings, state.Turn, resolution._players[playerId], commands.GetOrDefault(playerId), resolution._remainingMatter, resolution._potentialFightHexagons);
        }
        resolution.ResolveFights();
        resolution.DestroyBuildings();
        resolution.CancelResearchesWithoutDot();
        resolution.DefeatPlayers();
        return new TurnResult(resolution.BuildNextState(), resolution.BuildReport());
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

    /// <summary>
    /// Every army left after the fights destroys by the rule of <see cref="Destruction"/>, with the
    /// upgrade levels its player had at the start of the turn, like it fights: a research that
    /// completes in this turn counts from the next one.
    /// </summary>
    private void DestroyBuildings()
    {
        ImmutableArray<string> playerIds = _settings.SeatOrder();
        foreach (Hexagon hexagon in _state.Hexagons)
        {
            foreach (string attackerId in playerIds)
            {
                if (!_players[attackerId].Armies.TryGetValue(hexagon, out var army) || army.IsEmpty)
                {
                    continue;
                }
                foreach (string defenderId in playerIds)
                {
                    if (attackerId == defenderId)
                    {
                        continue;
                    }
                    PlayerStateBuilder defender = _players[defenderId];
                    if (!defender.Compounds.TryGetValue(hexagon, out var compound) || compound.IsEmpty)
                    {
                        continue;
                    }
                    Compound destroyedCompound = Destruction.Of(_settings, _state.PlayerStates[attackerId].UpgradeLevels, army, compound);
                    if (destroyedCompound.IsEmpty)
                    {
                        continue;
                    }
                    defender.Compounds.Merge(hexagon, -destroyedCompound);
                    _destructions.Add(new DestructionReport(hexagon, attackerId, defenderId, destroyedCompound));
                    CancelTrainings(defender, hexagon, destroyedCompound);
                }
            }
        }
    }

    /// <summary>
    /// Every destroyed building cancels one training that needs it,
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
        return _state with
        {
            Turn = (ushort)(1 + _state.Turn),
            PlayerStates = _players.ToImmutableDictionary(x => x.Key, x => x.Value.ToPlayerState(_settings)),
            RemainingMatter = _remainingMatter.ToImmutableDictionary(),
            NeutralArmies = _neutralArmies.ToImmutable()
        };
    }

    private TurnReport BuildReport()
    {
        return new TurnReport()
        {
            Activities = _players.ToImmutableDictionary(
                x => x.Key,
                x => x.Value.Report.ToReport(_state.PlayerStates[x.Key].Matter, x.Value.Matter)),
            Fights = _fights.ToImmutable(),
            // The hexagons are resolved in the order of a dictionary, which is none.
            Destructions = [.. _destructions.OrderBy(x => x.Hexagon)],
            Defeats = _defeats.ToImmutable()
        };
    }
}
