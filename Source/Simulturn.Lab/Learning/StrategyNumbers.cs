using Simulturn.Bots.Catalog.Search;

namespace Simulturn.Lab.Learning;

/// <summary>
/// The numbers of a <see cref="Strategy"/> the lab learns. A number that is not listed keeps its
/// default. The ranges only keep the search away from nonsense; a step is about what one would try
/// by hand, so that a step of any number matters about as much as one of any other.
/// </summary>
public static class StrategyNumbers
{
    public static ImmutableArray<StrategyNumber> All { get; } =
    [
        new(nameof(Strategy.Fields), 1, 4, 0.5),
        new(nameof(Strategy.DotsForAnotherField), 6, 40, 4),
        new(nameof(Strategy.FightersForAnotherField), 0, 20, 2),
        new(nameof(Strategy.FieldWorth), 300, 5000, 400),
        new(nameof(Strategy.MatterPerDot), 30, 500, 25),
        new(nameof(Strategy.DotsForTheNextField), 0, 8, 1),
        new(nameof(Strategy.DotLimit), 5, 80, 6),
        new(nameof(Strategy.EarlyTrainingBuildings), 0, 4, 0.5),
        new(nameof(Strategy.MatterPerTrainingBuilding), 100, 500, 40),
        new(nameof(Strategy.BuildingMargin), 0, 900, 80),
        new(nameof(Strategy.IncomeAhead), 0, 8, 0.6),
        new(nameof(Strategy.SpacePerTrainingBuilding), 0.5, 5, 0.3),
        new(nameof(Strategy.MatterPerSpace), 20, 200, 12),
        new(nameof(Strategy.TurnsAheadForAxes), -3, 5, 0.6),
        new(nameof(Strategy.ResearchMargin), 0.3, 8, 0.6),
        new(nameof(Strategy.CounterWeight), 0, 2, 0.15),
        new(nameof(Strategy.EvenWeight), 0, 2, 0.15),
        new(nameof(Strategy.OwnTypeBonus), 0, 0.5, 0.04),
        new(nameof(Strategy.NewTypeMargin), 0, 0.6, 0.05),
        new(nameof(Strategy.UnitsForOtherTypes), 0.5, 8, 0.5),
        new(nameof(Strategy.AttackRatio), 0.1, 5, 0.25),
        new(nameof(Strategy.NeighborRatio), 0.2, 4, 0.2),
        new(nameof(Strategy.RuinRatio), 0.1, 3, 0.15),
        new(nameof(Strategy.PassingRatio), 0, 2, 0.15),
        new(nameof(Strategy.LeanWeight), 0, 1, 0.12),
        new(nameof(Strategy.BuildingValue), 0, 20, 0.8),
        new(nameof(Strategy.DotValue), 0, 2, 0.15),
        new(nameof(Strategy.DistanceOffset), 0.2, 10, 0.8),
        new(nameof(Strategy.EscortRatio), 0.1, 3, 0.2),
        new(nameof(Strategy.EscortSize), 1, 12, 1.2),
        new(nameof(Strategy.GuardLoss), 0, 0.8, 0.07),
        new(nameof(Strategy.DefenseRange), 0, 6, 0.8),
        new(nameof(Strategy.ThreatRatio), 0.4, 2, 0.12),
        new(nameof(Strategy.SafeRatio), 0.4, 2, 0.12),
        new(nameof(Strategy.FleeRatio), 0.2, 2, 0.12),
        new(nameof(Strategy.RetakeRatio), 0.5, 3, 0.2)
    ];
}
