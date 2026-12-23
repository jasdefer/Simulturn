using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Core.Rules.Engine;

/// <summary>
/// The state a game starts with. It follows from the settings alone, and this is the only place
/// that builds it and the only place that refuses settings no game can start with.
/// </summary>
public static class StartState
{
    /// <summary>
    /// The state before the first turn: every player with the army and the buildings of its
    /// start hexagons, the start upgrades and the start matter, every hexagon with its matter
    /// and its neutral army.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// A player has the id reserved for the neutral armies (<see cref="Neutral.Id"/>), or a start
    /// hexagon holds a neutral army.
    /// </exception>
    public static GameState Of(GameSettings settings)
    {
        ImmutableDictionary<string, PlayerState> playerStates = settings.HexagonSettings
            .Where(x => x.Value.PlayerInitialization is not null)
            .GroupBy(x => x.Value.PlayerInitialization!.Value.StartingPlayerId)
            .ToImmutableDictionary(x => x.Key, x => PlayerOf(settings, x.Key, [.. x]));
        if (playerStates.ContainsKey(Neutral.Id))
        {
            throw new ArgumentException($"The player id '{Neutral.Id}' is reserved for the neutral armies.", nameof(settings));
        }

        ImmutableDictionary<Hexagon, Army> neutralArmies = settings.HexagonSettings
            .Where(x => !x.Value.NeutralArmy.IsEmpty)
            .ToImmutableDictionary(x => x.Key, x => x.Value.NeutralArmy);
        foreach (Hexagon hexagon in neutralArmies.Keys)
        {
            if (settings.HexagonSettings[hexagon].PlayerInitialization is not null)
            {
                throw new ArgumentException($"{hexagon} is a start hexagon and holds a neutral army. A player cannot start on a hexagon with guards.", nameof(settings));
            }
        }

        return new GameState()
        {
            GameSettings = settings,
            Turn = 0,
            PlayerStates = playerStates,
            RemainingMatter = settings.HexagonSettings.ToImmutableDictionary(x => x.Key, x => x.Value.Matter),
            NeutralArmies = neutralArmies
        };
    }

    /// <param name="startHexagons">The hexagons the player starts on, each with its settings.</param>
    private static PlayerState PlayerOf(GameSettings settings, string playerId, ImmutableArray<KeyValuePair<Hexagon, HexagonSettings>> startHexagons)
    {
        ImmutableDictionary<Hexagon, Army> armies = startHexagons.ToImmutableDictionary(x => x.Key, x => x.Value.PlayerInitialization!.Value.InitialArmy);
        ImmutableDictionary<Hexagon, Compound> compounds = startHexagons.ToImmutableDictionary(x => x.Key, x => x.Value.PlayerInitialization!.Value.InitialCompound);
        ImmutableDictionary<Upgrade, byte> upgradeLevels = UpgradeRules.StartLevels(settings, playerId);
        return new PlayerState()
        {
            Armies = armies,
            Compounds = compounds,
            AvailableSpace = Occupancy.AvailableSpace(settings, upgradeLevels, compounds.Values),
            UsedSpace = Occupancy.UsedSpace(settings, armies.Values, []),
            Constructions = ImmutableDictionary<TurnHexagon, Compound>.Empty,
            Trainings = ImmutableDictionary<TurnHexagon, Army>.Empty,
            Matter = UpgradeRules.StartMatter(settings, upgradeLevels),
            Researches = ImmutableDictionary<Hexagon, Research>.Empty,
            UpgradeLevels = upgradeLevels
        };
    }
}
