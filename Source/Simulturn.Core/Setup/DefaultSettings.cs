using Simulturn.Core.Rules.Extensions;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Upgrades;
using System.Collections.Frozen;

namespace Simulturn.Core.Setup;

/// <summary>
/// The standard rules of the game: costs, durations, armor, income and upgrades. This is the only
/// copy; tests, console, bots and a UI all start from here and differ only in their map.
/// </summary>
public static class DefaultSettings
{
    public const int DefaultStartMatter = 500;

    /// <summary>
    /// The standard rules on the given map, see <see cref="Maps"/> and <see cref="MapGenerator"/>.
    /// </summary>
    public static GameSettings Create(IReadOnlyDictionary<Hexagon, HexagonSettings> hexagonSettings, int startMatter = DefaultStartMatter, int seed = 1)
    {
        return new GameSettings()
        {
            Armor = new Compound() { Axis = 10, Dome = 20, Cube = 20, Plane = 30, Pyramid = 20 },
            ArmyCost = new Army() { Triangle = 200, Circle = 200, Square = 200, Dot = 75 },
            CompoundCost = new Compound() { Axis = 150, Dome = 150, Cube = 150, Plane = 350, Pyramid = 150 },
            ConstructionDuration = new Compound() { Axis = 2, Dome = 3, Cube = 3, Plane = 4, Pyramid = 3 },
            FightExponent = new Army() { Triangle = 150, Circle = 150, Square = 150, Dot = 0 },
            DotFightStrength = 25,
            Income = new Army() { Triangle = 0, Circle = 0, Square = 0, Dot = 10 },
            MovementRange = new Army() { Triangle = 1, Circle = 1, Square = 1, Dot = 1 },
            ProvidedSpace = new Compound() { Axis = 10, Dome = 0, Cube = 0, Plane = 10, Pyramid = 0 },
            RequiredSpace = new Army() { Triangle = 3, Circle = 3, Square = 3, Dot = 1 },
            Seed = seed,
            StartMatter = startMatter,
            PartialVisibilityRange = 2,
            VisibilityRange = 1,
            StructureDamage = new Army() { Triangle = 5, Circle = 5, Square = 5, Dot = 1 },
            TrainingDuration = new Army() { Triangle = 2, Circle = 2, Square = 2, Dot = 1 },
            StartUpgrades = FrozenDictionary<string, ImmutableArray<Upgrade>>.Empty,
            Upgrades = new Dictionary<Upgrade, UpgradeDefinition>()
            {
                [Upgrade.TriangleExponent] = ExponentUpgrade(Unit.Triangle),
                [Upgrade.CircleExponent] = ExponentUpgrade(Unit.Circle),
                [Upgrade.SquareExponent] = ExponentUpgrade(Unit.Square),
                [Upgrade.StartMatter] = new UpgradeDefinition()
                {
                    // Only a start upgrade (StartUpgrades) has an effect. No standard map offers it for research.
                    AffectedUnits = [],
                    Levels = [new UpgradeLevel(Cost: 100, Duration: 2, new StartMatterBonus(250))]
                },
                [Upgrade.AxisSpace] = new UpgradeDefinition()
                {
                    // An axis gives 11 and 12 space instead of 10.
                    AffectedUnits = [],
                    AffectedBuildings = [Building.Axis],
                    Levels =
                    [
                        new UpgradeLevel(Cost: 100, Duration: 2, new ProvidedSpaceBonus(1)),
                        new UpgradeLevel(Cost: 150, Duration: 3, new ProvidedSpaceBonus(2))
                    ]
                },
                [Upgrade.TriangleStructureDamage] = StructureDamageUpgrade(Unit.Triangle),
                [Upgrade.CircleStructureDamage] = StructureDamageUpgrade(Unit.Circle),
                [Upgrade.SquareStructureDamage] = StructureDamageUpgrade(Unit.Square)
            }.ToFrozenDictionary(),
            HexagonSettings = hexagonSettings.ToFrozenDictionary()
        };
    }

    /// <summary>
    /// Two levels that raise the fight exponent of one fighting unit from 1.5 to 1.6 and 1.7.
    /// Dots have no fight exponent and get no such upgrade.
    /// </summary>
    private static UpgradeDefinition ExponentUpgrade(Unit unit)
    {
        return new UpgradeDefinition()
        {
            AffectedUnits = [unit],
            Levels =
            [
                new UpgradeLevel(Cost: 150, Duration: 3, new FightExponentBonus(10)),
                new UpgradeLevel(Cost: 175, Duration: 4, new FightExponentBonus(20))
            ]
        };
    }

    /// <summary>
    /// Two levels that raise the damage of one fighting unit to buildings from 5 to 7 and 10. At
    /// 10 a single unit destroys an axis.
    /// </summary>
    private static UpgradeDefinition StructureDamageUpgrade(Unit unit)
    {
        return new UpgradeDefinition()
        {
            AffectedUnits = [unit],
            Levels =
            [
                new UpgradeLevel(Cost: 150, Duration: 3, new StructureDamageBonus(2)),
                new UpgradeLevel(Cost: 175, Duration: 4, new StructureDamageBonus(5))
            ]
        };
    }

    /// <summary>
    /// The standard rules on a generated map. The seed of the options is also the seed of the game.
    /// </summary>
    public static GameSettings Create(MapGeneratorOptions options, int startMatter = DefaultStartMatter)
    {
        return Create(MapGenerator.Generate(options), startMatter, options.Seed);
    }
}
