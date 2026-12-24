using Simulturn.Core.Rules.Engine;

namespace Simulturn.Core.Rules.Model.State;

public sealed record GameState
{
    public GameSettings GameSettings { get; init; }

    /// <summary>
    /// The hexagons of the map. They follow from the settings and are in no particular order.
    /// </summary>
    public ImmutableArray<Hexagon> Hexagons => GameSettings.HexagonSettings.Keys;

    /// <summary>
    /// The players of the game, the defeated ones included. They are in no particular order, see
    /// <see cref="GameSettings.SeatOrder"/>.
    /// </summary>
    public IEnumerable<string> PlayerIds => PlayerStates.Keys;

    public ImmutableDictionary<string, PlayerState> PlayerStates { get; init; }
    public ImmutableDictionary<Hexagon, int> RemainingMatter { get; init; }

    /// <summary>
    /// The neutral armies that are still standing, keyed by hexagon. Holds no empty entries.
    /// See <see cref="Neutral"/>.
    /// </summary>
    public ImmutableDictionary<Hexagon, Army> NeutralArmies { get; init; }

    public ushort Turn { get; init; }

    public GameState(GameSettings gameSettings)
    {
        GameSettings = gameSettings;
        RemainingMatter = GameSettings.HexagonSettings.ToImmutableDictionary(
            x => x.Key,
            x => x.Value.Matter);
        PlayerStates = GameSettings.HexagonSettings.Where(x => x.Value.PlayerInitialization is not null)
            .GroupBy(x => x.Value.PlayerInitialization!.Value.StartingPlayerId)
            .ToImmutableDictionary(x => x.Key, x =>
            {
                ImmutableDictionary<Upgrade, byte> upgradeLevels = UpgradeRules.StartLevels(GameSettings, x.Key);
                return new PlayerState()
                {
                    Armies = x.ToImmutableDictionary(y => y.Key, y => y.Value.PlayerInitialization!.Value.InitialArmy),
                    Compounds = x.ToImmutableDictionary(y => y.Key, y => y.Value.PlayerInitialization!.Value.InitialCompound),
                    AvailableSpace = Occupancy.AvailableSpace(GameSettings, upgradeLevels, x.Select(y => y.Value.PlayerInitialization!.Value.InitialCompound)),
                    UsedSpace = Occupancy.UsedSpace(GameSettings, x.Select(y => y.Value.PlayerInitialization!.Value.InitialArmy), []),
                    Constructions = ImmutableDictionary<TurnHexagon, Compound>.Empty,
                    Trainings = ImmutableDictionary<TurnHexagon, Army>.Empty,
                    Matter = UpgradeRules.StartMatter(GameSettings, upgradeLevels),
                    Researches = ImmutableDictionary<Hexagon, Research>.Empty,
                    UpgradeLevels = upgradeLevels
                };
            });
        if (PlayerStates.ContainsKey(Neutral.Id))
        {
            throw new ArgumentException($"The player id '{Neutral.Id}' is reserved for the neutral armies.", nameof(gameSettings));
        }
        NeutralArmies = GameSettings.HexagonSettings
            .Where(x => !x.Value.NeutralArmy.IsEmpty)
            .ToImmutableDictionary(x => x.Key, x => x.Value.NeutralArmy);
        foreach (Hexagon hexagon in NeutralArmies.Keys)
        {
            if (GameSettings.HexagonSettings[hexagon].PlayerInitialization is not null)
            {
                throw new ArgumentException($"{hexagon} is a start hexagon and holds a neutral army. A player cannot start on a hexagon with guards.", nameof(gameSettings));
            }
        }
    }
}
