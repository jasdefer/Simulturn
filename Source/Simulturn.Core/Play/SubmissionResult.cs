using Simulturn.Core.Model.State.Validation;

namespace Simulturn.Core.Play;

/// <summary>
/// What <see cref="Session.Submit"/> makes of the commands of one player. Only
/// <see cref="Accepted"/> and <see cref="TurnResolved"/> give a new session, every other
/// case changes nothing.
/// </summary>
public union SubmissionResult(Accepted, TurnResolved, AlreadySubmitted, GameOver, BrokenRules)
{
    public override string ToString() => Value?.ToString() ?? nameof(SubmissionResult);
}

/// <summary>
/// The commands are taken, the turn stays open until the other players have submitted.
/// </summary>
public sealed record Accepted(GameSession Session);

/// <summary>
/// The commands are taken and were the last ones awaited: the turn is resolved.
/// </summary>
public sealed record TurnResolved(GameSession Session);

/// <summary>
/// The player has already submitted for the open turn. A submission is final.
/// </summary>
public sealed record AlreadySubmitted;

/// <summary>
/// The game has ended, no turn is open.
/// </summary>
public sealed record GameOver;

/// <summary>
/// The rules the commands break, never empty. The turn stays open and the player may submit again.
/// </summary>
public sealed record BrokenRules(ImmutableArray<CommandValidation> Validations);
