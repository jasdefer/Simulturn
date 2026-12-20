using Simulturn.Bots.Catalog;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Bots.Test;

/// <summary>
/// One game of a bot against an <see cref="IdleBot"/>, played through <see cref="Match.Play"/>:
/// the states from the start on, one after every turn, and the commands of the bot turn by turn.
/// The game may end before the turns are played.
/// </summary>
public sealed record BotGame(List<GameState> States, List<IReadOnlyDictionary<Hexagon, Command>> Commands)
{
    public const string Player = "Player01";
    public const string Opponent = "Player02";

    public static BotGame Play(GameSettings settings, IBot bot, int turns)
    {
        List<GameState> states = [];
        List<IReadOnlyDictionary<Hexagon, Command>> commands = [];
        Dictionary<string, IBot> bots = new()
        {
            { Player, new ScriptedBot(view => Recorded(commands, bot.GetCommands(view))) },
            { Opponent, new IdleBot() }
        };
        Match.Play(settings, bots, new MatchLimits() { MaxTurns = (ushort)turns }, turn => states.Add(turn.State));
        return new BotGame(states, commands);
    }

    private static IReadOnlyDictionary<Hexagon, Command> Recorded(List<IReadOnlyDictionary<Hexagon, Command>> commands, IReadOnlyDictionary<Hexagon, Command> given)
    {
        commands.Add(given);
        return given;
    }
}
