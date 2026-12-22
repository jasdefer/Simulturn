using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Core.Rules.Engine;

internal sealed class PlayerStateBuilder
{
    private PlayerStateBuilder() { }

    public int Matter { get; set; }
    public required ImmutableDictionary<Hexagon, Army>.Builder Armies { get; init; }
    public required ImmutableDictionary<Hexagon, Compound>.Builder Compounds { get; init; }
    public required ImmutableDictionary<TurnHexagon, Army>.Builder Trainings { get; init; }
    public required ImmutableDictionary<TurnHexagon, Compound>.Builder Constructions { get; init; }
    public required ImmutableDictionary<Hexagon, Research>.Builder Researches { get; init; }
    public required ImmutableDictionary<Upgrade, byte>.Builder UpgradeLevels { get; init; }

    /// <summary>
    /// What happens to the player in this turn. Not part of the state: it goes into the report.
    /// </summary>
    public PlayerReportBuilder Report { get; private set; } = new();

    /// <summary>
    /// Forgets the report of the turn, for a builder that goes on into the next turn.
    /// </summary>
    public void StartNextTurn()
    {
        Report = new();
    }

    /// <summary>
    /// The state of the player after the turn. The space is not carried on through the turn: it
    /// follows from what the player holds at its end (<see cref="Occupancy.AvailableSpace"/>,
    /// <see cref="Occupancy.UsedSpace"/>).
    /// </summary>
    public PlayerState ToPlayerState(GameSettings settings)
    {
        return new PlayerState()
        {
            Matter = Matter,
            UsedSpace = Occupancy.UsedSpace(settings, Armies.Values, Trainings.Values),
            AvailableSpace = Occupancy.AvailableSpace(settings, UpgradeLevels, Compounds.Values),
            Armies = Armies.ToImmutableDictionary(),
            Compounds = Compounds.ToImmutableDictionary(),
            Trainings = Trainings.ToImmutableDictionary(),
            Constructions = Constructions.ToImmutableDictionary(),
            Researches = Researches.ToImmutableDictionary(),
            UpgradeLevels = UpgradeLevels.ToImmutableDictionary()
        };
    }

    public static PlayerStateBuilder FromPlayerState(PlayerState playerState)
    {
        return new PlayerStateBuilder
        {
            Matter = playerState.Matter,
            Armies = playerState.Armies.ToBuilder(),
            Compounds = playerState.Compounds.ToBuilder(),
            Trainings = playerState.Trainings.ToBuilder(),
            Constructions = playerState.Constructions.ToBuilder(),
            Researches = playerState.Researches.ToBuilder(),
            UpgradeLevels = playerState.UpgradeLevels.ToBuilder()
        };
    }
}
