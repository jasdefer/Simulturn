using Simulturn.Core.Assessment;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Bots.Catalog.Rules;

/// <summary>
/// Plays by fixed rules that it derives from the settings, no number is built in. A turn has
/// three phases: it moves its units, it works out what it lacks in the turn an order would
/// complete in (<see cref="Economy"/>), and it orders one need after the other, as much of it
/// as the engine allows (<see cref="Purchasing"/>). Where choices are equal it rolls dice with
/// its seed. It keeps only what spans turns: what it knows (<see cref="Knowledge"/>: its memories,
/// the units the opponents kept in their last fights with it), the target of its pioneer and its
/// scout.
/// </summary>
public sealed class RuleBot : IBot
{
    private readonly Random _random;
    private readonly RuleBotOptions _options;
    private Knowledge? _knowledge;
    private Pioneer? _pioneer;
    private Scout? _scout;

    public RuleBot(int seed, RuleBotOptions? options = null)
    {
        _random = new Random(seed);
        _options = options ?? new RuleBotOptions();
    }

    public IReadOnlyDictionary<Hexagon, Command> GetCommands(PlayerGameState view)
    {
        Knowledge knowledge = Knowledge.After(_knowledge, view);
        _knowledge = knowledge;
        CommandsBuilder commands = new();
        if (Standing.IsDefeated(view.PlayerState))
        {
            return commands.ToImmutable();
        }

        Situation situation = new(view);
        OpponentModel opponents = new(view, knowledge);
        Scout? scout = _scout;
        if (_options.Scout)
        {
            _scout = Scouting.Move(situation, knowledge, commands, _scout, _random);
        }
        _pioneer = DotMoves.Move(situation, knowledge, commands, _pioneer, scout, _random);
        ArmyMoves.Move(situation, knowledge, opponents, commands, scout, _options, _random);
        Plan plan = Economy.Needs(situation, knowledge, opponents, commands, _pioneer, scout, _random);
        Purchasing.Order(situation, plan, commands);
        return commands.ToImmutable();
    }
}
