namespace Simulturn.Bots.Catalog.Search;

/// <summary>
/// What a player is after and how careful it is, in numbers. <see cref="Steward"/> turns it into
/// the orders of a turn; a bot that plays ahead compares strategies.
/// <para>
/// The default numbers are the ones of the <see cref="SearchBot"/>, found in the arena by hand. Whatever
/// is a price, a duration or a fight comes from the engine and is no number here.
/// </para>
/// </summary>
public sealed record Strategy
{
    /// <summary>
    /// The number of hexagons with a plane the player wants to live on.
    /// </summary>
    public int Fields { get; init; } = 1;

    /// <summary>
    /// The dots and the fighting units from which on the player wants one field more than <see cref="Fields"/>.
    /// </summary>
    public double DotsForAnotherField { get; init; } = 20;

    /// <inheritdoc cref="DotsForAnotherField"/>
    public double FightersForAnotherField { get; init; } = 4;

    /// <summary>
    /// Below this matter a hexagon is no longer a field: it runs out before the next one is ready.
    /// </summary>
    public double FieldWorth { get; init; } = 1500;

    /// <summary>
    /// The matter left on a field for every dot the player wants on it, up to what the field can take.
    /// </summary>
    public double MatterPerDot { get; init; } = 100;

    /// <summary>
    /// The dots the player trains ahead for the next field.
    /// </summary>
    public int DotsForTheNextField { get; init; } = 2;

    /// <summary>
    /// The most dots the player trains, whatever its fields could take. A low limit turns all
    /// matter into an early army.
    /// </summary>
    public int DotLimit { get; init; } = int.MaxValue;

    /// <summary>
    /// The dots left on a field from which on one of them may leave to watch the opponents, less
    /// where the field needs less.
    /// </summary>
    public double DotsBeforeALookout { get; init; } = 10;

    /// <summary>
    /// Whether the player makes sure to keep dots: it trains the first one before it spends or saves
    /// matter for anything else, since without a dot it neither earns nor builds, and it trains none
    /// where an army waits for it.
    /// </summary>
    public bool SecuresDots { get; init; } = true;

    /// <summary>
    /// The training buildings the player orders before it fills up its harvesters.
    /// </summary>
    public int EarlyTrainingBuildings { get; init; }

    /// <summary>
    /// The matter two turns ahead a training building uses up with its units and their space, and
    /// what must be left beyond that before another one is ordered.
    /// </summary>
    public double MatterPerTrainingBuilding { get; init; } = 245;

    /// <inheritdoc cref="MatterPerTrainingBuilding"/>
    public double BuildingMargin { get; init; } = 300;

    /// <summary>
    /// The turns of income that count as matter at hand for another training building.
    /// </summary>
    public double IncomeAhead { get; init; } = 2;

    /// <summary>
    /// The space a training building uses per turn, the matter a player needs per turn to use one
    /// space, and the turns an axis is ordered ahead of its need beyond its construction.
    /// </summary>
    public double SpacePerTrainingBuilding { get; init; } = 1.5;

    /// <inheritdoc cref="SpacePerTrainingBuilding"/>
    public double MatterPerSpace { get; init; } = 60;

    /// <inheritdoc cref="SpacePerTrainingBuilding"/>
    public double TurnsAheadForAxes { get; init; } = 1;

    /// <summary>
    /// Whether the player researches where it pays.
    /// </summary>
    public bool Research { get; init; } = true;

    /// <summary>
    /// How much more a research must bring than the units its matter would buy: it comes later.
    /// </summary>
    public double ResearchMargin { get; init; } = 2;

    /// <summary>
    /// Whether the player keeps its training buildings equally busy instead of answering the army
    /// of its opponents. It is what a bot assumes of an opponent whose units it does not see.
    /// </summary>
    public bool Spread { get; init; }

    /// <summary>
    /// What an army is worth against the counter of its most common type and against equal parts,
    /// beside the army the opponents are believed to have. The first keeps the own army mixed: with
    /// less of it the player trains a single type for the whole game, with more it no longer answers
    /// what it knows.
    /// </summary>
    public double CounterWeight { get; init; } = 0.4;

    /// <inheritdoc cref="CounterWeight"/>
    public double EvenWeight { get; init; } = 0.5;

    /// <summary>
    /// What a type is worth more because the player has ten units of it, and how much better another
    /// type must be than the ones it can train before it builds for it.
    /// </summary>
    public double OwnTypeBonus { get; init; } = 0.05;

    /// <inheritdoc cref="OwnTypeBonus"/>
    public double NewTypeMargin { get; init; } = 0.05;

    /// <summary>
    /// The matter, in prices of a unit, from which on the player trains the types it does not prefer too.
    /// </summary>
    public double UnitsForOtherTypes { get; init; } = 2;

    /// <summary>
    /// How many times the strength of the defenders an army needs before it attacks. Infinity never attacks.
    /// </summary>
    public double AttackRatio { get; init; } = 1.3;

    /// <summary>
    /// The same for an army of an opponent next to the main army, where that takes less.
    /// </summary>
    public double NeighborRatio { get; init; } = double.PositiveInfinity;

    /// <summary>
    /// The attack ratio of a player that will never earn anything again.
    /// </summary>
    public double RuinRatio { get; init; } = 0.7;

    /// <summary>
    /// The strength against the whole force of the opponents an army needs to leave its only base.
    /// </summary>
    public double PassingRatio { get; init; } = 0.9;

    /// <summary>
    /// How much the strength of an army against an opponent leans on the case that the opponent has
    /// the counter: 0 trusts the types the player believes in, 1 only looks at the counter.
    /// </summary>
    public double LeanWeight { get; init; } = 0.5;

    /// <summary>
    /// What a building is worth as a target beside a fighting unit.
    /// </summary>
    public double BuildingValue { get; init; } = 3;

    /// <summary>
    /// What a dot is worth as a target beside a fighting unit. Dots are often only imagined: if they
    /// were worth as much, an army would chase them past a building it could raze.
    /// </summary>
    public double DotValue { get; init; } = 0.5;

    /// <summary>
    /// How little the way to a target counts: a target twice as far, measured from this many
    /// hexagons before the army, is worth half.
    /// </summary>
    public double DistanceOffset { get; init; } = 2;

    /// <summary>
    /// Whether a group goes around what it does not beat, even if that leads away from its goal at
    /// first. Otherwise it waits until the straight way is free.
    /// </summary>
    public bool Detours { get; init; } = true;

    /// <summary>
    /// Whether the player takes the hexagon further ahead where two are equally good, as seen from
    /// its seat (<see cref="SeatOrder"/>). Otherwise the order of the hexagons decides, which sends
    /// one seat ahead and holds the other one back.
    /// </summary>
    public bool ForwardFirst { get; init; } = true;

    /// <summary>
    /// The strength and the size of an army that settles a hexagon next to an opponent.
    /// </summary>
    public double EscortRatio { get; init; } = 1.2;

    /// <inheritdoc cref="EscortRatio"/>
    public double EscortSize { get; init; } = 4;

    /// <summary>
    /// The part of an army a neutral army may cost.
    /// </summary>
    public double GuardLoss { get; init; } = 0.15;

    /// <summary>
    /// How far a group goes to defend own buildings instead of joining the main army.
    /// </summary>
    public int DefenseRange { get; init; } = 3;

    /// <summary>
    /// The strength from which on an army defends own buildings an opponent is about to reach.
    /// </summary>
    public double ThreatRatio { get; init; } = 1;

    /// <summary>
    /// The strength a group needs to go where an opponent can be next turn.
    /// </summary>
    public double SafeRatio { get; init; } = 1;

    /// <summary>
    /// The strength below which dots leave their field for a turn.
    /// </summary>
    public double FleeRatio { get; init; } = 0.9;

    /// <summary>
    /// The strength of dots that go back to the field they were driven from.
    /// </summary>
    public double RetakeRatio { get; init; } = 1.1;
}
