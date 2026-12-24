using Simulturn.Core.Rules.Model;

namespace Simulturn.Core.Setup;

/// <summary>
/// Where the upgrades of a generated map can be researched.
/// </summary>
public enum ResearchLocation
{
    /// <summary>On the contested hexagon in the middle of the map.</summary>
    Center,

    /// <summary>On the start hexagon of every player.</summary>
    StartHexagons
}

/// <summary>
/// The parameters of <see cref="MapGenerator"/>. The same options always produce the same map.
/// The presets <see cref="Open"/>, <see cref="HomeOnly"/>, <see cref="Expansions"/> and <see cref="Guarded"/> are the
/// map types; adjust them with a <c>with</c> expression.
/// </summary>
public sealed record MapGeneratorOptions
{
    /// <summary>
    /// Matter on every hexagon, upgrades researchable in the center.
    /// Expanding is always possible and never contested for long. Not a map type of a real game
    /// (<see cref="Playable"/>): the preset for tests and the console harness.
    /// </summary>
    public static MapGeneratorOptions Open { get; } = new();

    /// <summary>
    /// All matter sits on the start hexagons, expanding is impossible.
    /// Upgrades are researchable at home. A pure production and timing fight.
    /// </summary>
    public static MapGeneratorOptions HomeOnly { get; } = new()
    {
        Radius = 2,
        HexagonMatter = 0,
        StartHexagonMatter = 12000,
        ResearchLocation = ResearchLocation.StartHexagons
    };

    /// <summary>
    /// Small starting reserves, one expansion close to home per player and a rich contested
    /// center where the upgrades are researchable. Expanding and fighting for the middle
    /// is mandatory.
    /// </summary>
    public static MapGeneratorOptions Expansions { get; } = new()
    {
        HexagonMatter = 0,
        StartHexagonMatter = 5000,
        ExpansionsPerPlayer = 1,
        ExpansionMatter = 10000,
        CenterMatter = 15000
    };

    /// <summary>
    /// <see cref="Expansions"/> with neutral armies in the center and on every expansion:
    /// whoever expands or takes the middle has to fight for it first.
    /// </summary>
    public static MapGeneratorOptions Guarded { get; } = Expansions with
    {
        CenterGuard = new Army() { Triangle = 2, Circle = 2, Square = 2 },
        ExpansionGuard = new Army() { Dot = 3 }
    };

    /// <summary>
    /// The map types a real game is played on, by name: every preset but <see cref="Open"/>. The
    /// arena and the tests of the bots play them.
    /// </summary>
    public static ImmutableArray<MapType> Playable { get; } =
    [
        new MapType(nameof(HomeOnly), HomeOnly),
        new MapType(nameof(Expansions), Expansions),
        new MapType(nameof(Guarded), Guarded)
    ];

    /// <summary>
    /// The playable map type with the name, or null when none has it. Only for a name that comes
    /// from outside (an address, a list of the browser); code that knows its map type names the preset.
    /// </summary>
    public static MapType? Find(string? name)
    {
        return Playable.FirstOrDefault(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// The players in seat order. Only 2, 3 and 6 players can be placed exactly symmetric on a hexagon grid.
    /// </summary>
    public ImmutableArray<string> PlayerIds { get; init; } = Maps.PlayerIds(2);

    /// <summary>
    /// The map is a disc of all hexagons within this distance to the center.
    /// </summary>
    public int Radius { get; init; } = 3;

    /// <summary>
    /// The distance of the start hexagons to the center. Without a value the players start on the edge.
    /// </summary>
    public int? StartRing { get; init; }

    /// <summary>
    /// Decides where the expansions lie. Maps without expansions do not depend on the seed.
    /// </summary>
    public int Seed { get; init; } = 1;

    /// <summary>
    /// The matter on every hexagon that is neither a start hexagon nor an expansion nor a center with its own matter.
    /// </summary>
    public int HexagonMatter { get; init; } = 10000;

    public int StartHexagonMatter { get; init; } = 10000;

    /// <summary>
    /// The matter in the center. Without a value the center is a hexagon like any other.
    /// </summary>
    public int? CenterMatter { get; init; }

    /// <summary>
    /// The number of hexagons with <see cref="ExpansionMatter"/> every player gets on their side of the map.
    /// </summary>
    public int ExpansionsPerPlayer { get; init; }

    public int ExpansionMatter { get; init; } = 10000;

    /// <summary>
    /// How far an expansion may be away from the start hexagon of its player.
    /// </summary>
    public int MaxExpansionDistance { get; init; } = 2;

    public ImmutableHashSet<Upgrade> ResearchableUpgrades { get; init; } =
    [
        Upgrade.TriangleExponent, Upgrade.CircleExponent, Upgrade.SquareExponent,
        Upgrade.AxisSpace,
        Upgrade.TriangleStructureDamage, Upgrade.CircleStructureDamage, Upgrade.SquareStructureDamage
    ];

    public ResearchLocation ResearchLocation { get; init; } = ResearchLocation.Center;

    /// <summary>
    /// The neutral army that guards the center, see <see cref="Neutral"/>. Empty by default: no guard.
    /// </summary>
    public Army CenterGuard { get; init; } = Army.Empty;

    /// <summary>
    /// The neutral army that guards every expansion. Empty by default: no guard.
    /// </summary>
    public Army ExpansionGuard { get; init; } = Army.Empty;

    public Army StartArmy { get; init; } = Maps.StartArmy;

    public Compound StartCompound { get; init; } = Maps.StartCompound;
}

/// <summary>
/// A preset of <see cref="MapGeneratorOptions"/> by name.
/// </summary>
public sealed record MapType(string Name, MapGeneratorOptions Options)
{
    public override string ToString() => Name;
}
