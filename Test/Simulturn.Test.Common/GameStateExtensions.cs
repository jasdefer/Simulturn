using Shouldly;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Test.Common;

public static class GameStateExtensions
{
    extension(GameState state)
    {
        /// <summary>
        /// The state after one turn, resolved by <see cref="TurnResolution.Resolve"/> without the submissions of <see cref="Game"/>: the commands must pass <see cref="CommandValidator.Validate"/>,
        /// and the resulting state must satisfy every state invariant.
        /// </summary>
        public GameState AfterTurn<TCommands>(IReadOnlyDictionary<string, TCommands> commands, bool validateCommands = true)
            where TCommands : IReadOnlyDictionary<Hexagon, Command>
        {
            return state.ResolveTurn(commands, validateCommands).State;
        }

        /// <summary>
        /// Like <see cref="AfterTurn"/>, for tests that also check the report of the turn.
        /// </summary>
        public TurnResult ResolveTurn<TCommands>(IReadOnlyDictionary<string, TCommands> commands, bool validateCommands = true)
            where TCommands : IReadOnlyDictionary<Hexagon, Command>
        {
            if (validateCommands)
            {
                foreach ((string playerId, TCommands playerCommands) in commands)
                {
                    CommandValidator.Validate(state, playerId, playerCommands).ShouldBeEmpty($"The commands of {playerId} on turn {state.Turn} are invalid.");
                }
            }
            TurnResult result = TurnResolution.Resolve(state, commands);
            StateInvariants.CheckState(result.State).ShouldBeEmpty($"The state after turn {state.Turn} violates an invariant.");
            return result;
        }

        /// <summary>
        /// The state with the state of one player changed, for a situation that would take many turns to play.
        /// </summary>
        public GameState WithPlayer(string playerId, Func<PlayerState, PlayerState> change)
        {
            return state with { PlayerStates = state.PlayerStates.SetItem(playerId, change(state.PlayerStates[playerId])) };
        }

        /// <summary>
        /// Resolves a turn without any commands.
        /// </summary>
        public GameState AfterEmptyTurn()
        {
            return state.AfterTurn(new Dictionary<string, Dictionary<Hexagon, Command>>());
        }

        /// <summary>
        /// Resolves empty turns until the player has no pending research, at most ten.
        /// </summary>
        public GameState PlayUntilResearchesComplete(string playerId)
        {
            GameState current = state;
            for (int turn = 0; turn < 10 && !current.PlayerStates[playerId].Researches.IsEmpty; turn++)
            {
                current = current.AfterEmptyTurn();
            }
            current.PlayerStates[playerId].Researches.ShouldBeEmpty($"The researches of {playerId} did not complete within ten turns.");
            return current;
        }
    }
}
