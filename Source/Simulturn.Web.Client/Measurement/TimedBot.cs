using System.Diagnostics;
using Simulturn.Bots;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Web.Client.Measurement;

/// <summary>
/// Plays what the bot inside plays and keeps how long every turn took, in milliseconds.
/// </summary>
public sealed class TimedBot(IBot bot) : IBot
{
    private readonly List<double> _turns = [];

    public IReadOnlyList<double> Turns => _turns;

    public IReadOnlyDictionary<Hexagon, Command> GetCommands(PlayerGameState view)
    {
        long start = Stopwatch.GetTimestamp();
        IReadOnlyDictionary<Hexagon, Command> commands = bot.GetCommands(view);
        _turns.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
        return commands;
    }
}
