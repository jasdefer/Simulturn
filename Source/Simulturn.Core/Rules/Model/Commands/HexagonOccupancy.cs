namespace Simulturn.Core.Rules.Model.Commands;

/// <summary>
/// What a player has on one hexagon and what the orders keep busy there: the state of the player
/// together with the commands of the turn. Without commands it is the state alone. Built by
/// <see cref="Engine.Occupancy.On(State.PlayerState, IReadOnlyDictionary{Hexagon, Command}, Hexagon)"/>;
/// what is free on the hexagon tell the functions of <see cref="Engine.Occupancy"/> that take it.
/// </summary>
/// <param name="Army">The army of the player on the hexagon at the start of the turn.</param>
/// <param name="Departing">The units the commands move off the hexagon.</param>
/// <param name="ArrivingDots">The dots the commands move onto the hexagon.</param>
/// <param name="Compound">The buildings of the player on the hexagon.</param>
/// <param name="Trainings">The pending trainings and the ones the commands order, whatever their completion turn.</param>
/// <param name="Constructions">The pending constructions and the ones the commands order, whatever their completion turn.</param>
/// <param name="Research">Whether a research is pending on the hexagon or the commands order one.</param>
public sealed record HexagonOccupancy(Army Army, Army Departing, int ArrivingDots, Compound Compound, Army Trainings, Compound Constructions, bool Research)
{
    /// <summary>
    /// The units that do not leave the hexagon. Units that arrive are not part of it.
    /// </summary>
    public Army Staying => Army - Departing;
}
