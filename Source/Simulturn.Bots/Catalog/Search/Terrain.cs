using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;

namespace Simulturn.Bots.Catalog.Search;

/// <summary>
/// What the <see cref="SearchBot"/> reads from the settings again and again, worked out once per
/// game: the hexagons and the players in a fixed order, where an army gets to in one turn and
/// at which distance units are seen. It holds no rule: every value comes from the engine.
/// </summary>
internal sealed class Terrain
{
    private readonly Dictionary<(Hexagon Origin, int Types), ImmutableArray<Hexagon>> _reachable = [];
    private readonly bool[] _seesUnits;
    private readonly bool[] _seesBuildings;

    public Terrain(GameSettings settings)
    {
        Settings = settings;
        Hexagons = [.. settings.HexagonSettings.Keys.Order()];
        Players = settings.SeatOrder();
        int diameter = Hexagons.Max(x => Hexagons.Max(x.DistanceTo));
        _seesUnits = [.. Enumerable.Range(0, diameter + 1).Select(x => FogOfWar.VisibilityAt(settings, x) >= FogOfWar.UnitObservationThreshold)];
        _seesBuildings = [.. Enumerable.Range(0, diameter + 1).Select(x => FogOfWar.VisibilityAt(settings, x) >= FogOfWar.StaticObservationThreshold)];
        Homes = Players.ToImmutableDictionary(
            x => x,
            x => Hexagons.First(y => settings.HexagonSettings[y].PlayerInitialization?.StartingPlayerId == x));
        ResearchHexagons = [.. Hexagons.Where(x => !settings.HexagonSettings[x].ResearchableUpgrades.IsEmpty)];
    }

    public GameSettings Settings { get; }

    /// <summary>
    /// All hexagons of the map in their order.
    /// </summary>
    public ImmutableArray<Hexagon> Hexagons { get; }

    /// <summary>
    /// The players in seat order.
    /// </summary>
    public ImmutableArray<string> Players { get; }

    /// <summary>
    /// The first start hexagon of every player.
    /// </summary>
    public ImmutableDictionary<string, Hexagon> Homes { get; }

    /// <summary>
    /// The hexagons that offer an upgrade for research.
    /// </summary>
    public ImmutableArray<Hexagon> ResearchHexagons { get; }

    /// <summary>
    /// The hexagons the whole army reaches from the origin in one turn, in their order.
    /// </summary>
    public ImmutableArray<Hexagon> Reachable(Hexagon origin, Army army)
    {
        int types = (army.Dot > 0 ? 1 : 0) | (army.Triangle > 0 ? 2 : 0) | (army.Circle > 0 ? 4 : 0) | (army.Square > 0 ? 8 : 0);
        if (_reachable.TryGetValue((origin, types), out ImmutableArray<Hexagon> known))
        {
            return known;
        }
        Army probe = Army.PerUnit(unit => army[unit] > 0 ? 1 : 0);
        ImmutableArray<Hexagon> reachable = probe.IsEmpty
            ? []
            : [.. Movement.Destinations(Settings, origin, probe).Where(x => x.Value == probe).Select(x => x.Key).Order()];
        _reachable.Add((origin, types), reachable);
        return reachable;
    }

    /// <summary>
    /// Whether the whole army gets from the origin to the destination in one turn.
    /// </summary>
    public bool Reaches(Hexagon origin, Hexagon destination, Army army)
    {
        return Reachable(origin, army).Contains(destination);
    }

    /// <summary>
    /// Whether an army sees the units on a hexagon at the distance.
    /// </summary>
    public bool SeesUnits(int distance)
    {
        return distance < _seesUnits.Length && _seesUnits[distance];
    }

    /// <summary>
    /// Whether an army sees the buildings and the matter on a hexagon at the distance.
    /// </summary>
    public bool SeesBuildings(int distance)
    {
        return distance < _seesBuildings.Length && _seesBuildings[distance];
    }
}
