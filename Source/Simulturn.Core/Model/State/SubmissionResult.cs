using Simulturn.Core.Model.State.Validation;

namespace Simulturn.Core.Model.State;

/// <summary>
/// What <see cref="Engine.Game.Submit"/> makes of the commands of a player: the turn to go on
/// with and the answer for the player. A submission that was not taken leaves the turn as it was.
/// </summary>
public sealed record SubmissionResult(OpenTurn Turn, SubmissionAnswer Answer);

/// <summary>
/// The answer a player gets for a submission. No case holds anything of the game state, so it
/// can be handed to the player as it is.
/// </summary>
public union SubmissionAnswer(Accepted, TurnResolved, Refused, AlreadySubmitted, WrongTurn, GameOver)
{
    public override string ToString() => Value?.ToString() ?? nameof(SubmissionAnswer);
}

/// <summary>
/// The commands are taken, other players are still awaited.
/// </summary>
public sealed record Accepted;

/// <summary>
/// The commands are taken and were the last ones awaited: the turn is resolved.
/// </summary>
public sealed record TurnResolved;

/// <summary>
/// The commands break rules and are not taken. The player may submit again.
/// </summary>
public sealed record Refused(ImmutableArray<CommandValidation> Validations);

/// <summary>
/// The player has already submitted for the open turn. A submission is final.
/// </summary>
public sealed record AlreadySubmitted(string PlayerId);

/// <summary>
/// The commands were made for another turn than the open one.
/// </summary>
public sealed record WrongTurn(ushort Submitted, ushort Open);

/// <summary>
/// The game is over, no turn is open.
/// </summary>
public sealed record GameOver;
