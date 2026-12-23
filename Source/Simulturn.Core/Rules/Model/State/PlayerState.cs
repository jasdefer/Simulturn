namespace Simulturn.Core.Rules.Model.State;

public sealed record PlayerState
{
    public int Matter { get; init; }

    /// <summary>
    /// The space the units of the player take, the ones in training included. It follows from the
    /// armies and the trainings (<see cref="Engine.Occupancy.UsedSpace"/>) and is kept here on purpose:
    /// the start state and every turn resolution work it out once, so that <see cref="Engine.Costs.Budget"/>
    /// does not add it up again for every validation and every question of a client within a turn.
    /// Whoever changes the armies or the trainings of a state by hand has to set it too.
    /// </summary>
    public int UsedSpace { get; init; }

    /// <summary>
    /// The space the buildings of the player give. Like <see cref="UsedSpace"/> it follows from the rest
    /// of the state (<see cref="Engine.Occupancy.AvailableSpace"/>, from the buildings and the upgrade
    /// levels) and is kept for the same reason.
    /// </summary>
    public int AvailableSpace { get; init; }

    public required ImmutableDictionary<Hexagon, Army> Armies { get; init; }
    public required ImmutableDictionary<Hexagon, Compound> Compounds { get; init; }
    /// <summary>
    /// The pending trainings, keyed by completion turn and hexagon. Holds no empty entries.
    /// </summary>
    public required ImmutableDictionary<TurnHexagon, Army> Trainings { get; init; }
    /// <summary>
    /// The pending constructions, keyed by completion turn and hexagon. Holds no empty entries.
    /// </summary>
    public required ImmutableDictionary<TurnHexagon, Compound> Constructions { get; init; }
    /// <summary>
    /// The pending researches, keyed by hexagon. A hexagon hosts at most one research, and an
    /// upgrade is researched on at most one hexagon at a time (work item research-cost-and-duration).
    /// </summary>
    public required ImmutableDictionary<Hexagon, Research> Researches { get; init; }
    /// <summary>
    /// A level of 0 means the upgrade is not researched and is equivalent to not having the element in the dictionary.
    /// </summary>
    public ImmutableDictionary<Upgrade, byte> UpgradeLevels { get; init; } = ImmutableDictionary<Upgrade, byte>.Empty;

    /// <summary>
    /// The upgrades with a pending research. The next level of such an upgrade can only be
    /// started once the pending research has completed.
    /// </summary>
    public ImmutableHashSet<Upgrade> UpgradesInResearch()
    {
        return Researches.Values.Select(research => research.Upgrade).ToImmutableHashSet();
    }
}
