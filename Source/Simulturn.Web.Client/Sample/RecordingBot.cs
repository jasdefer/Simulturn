using System.Collections.Immutable;
using Simulturn.Bots;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Web.Client.Sample;

/// <summary>
/// Plays what the bot inside plays and passes on the commands of every turn: the game itself
/// forgets them once the turn is resolved.
/// </summary>
public sealed class RecordingBot(IBot bot, Action<PlayerGameState, ImmutableDictionary<Hexagon, Command>> onCommands) : IBot
{
    public IReadOnlyDictionary<Hexagon, Command> GetCommands(PlayerGameState view)
    {
        ImmutableDictionary<Hexagon, Command> commands = bot.GetCommands(view).ToImmutableDictionary();
        onCommands(view, commands);
        return commands;
    }
}
