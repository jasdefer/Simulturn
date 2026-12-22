using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Bots.Catalog.Search;

/// <summary>
/// Plays a game state on for some turns, every player by its <see cref="Script"/>, through the
/// turn resolution of the engine. It ends early once a player is defeated.
/// </summary>
internal static class Playout
{
    /// <summary>
    /// The state after at most the given number of turns, and the number of turns played.
    /// </summary>
    public static (GameState State, int Turns) Run(GameState state, IReadOnlyDictionary<string, Script> scripts, int turns)
    {
        Dictionary<string, Dictionary<Hexagon, Command>> commands = [];
        for (int turn = 0; turn < turns; turn++)
        {
            commands.Clear();
            foreach ((string playerId, Script script) in scripts)
            {
                if (Standing.IsDefeated(state.PlayerStates[playerId]))
                {
                    return (state, turn);
                }
                commands.Add(playerId, script.Commands(state));
            }
            state = TurnResolution.Resolve(state, commands).State;
        }
        return (state, turns);
    }
}
