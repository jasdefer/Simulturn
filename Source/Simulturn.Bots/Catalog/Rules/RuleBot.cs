using Simulturn.Core.Assessment;
using Simulturn.Core.Engine;
using Simulturn.Core.Model;
using Simulturn.Core.Model.Commands;
using Simulturn.Core.Model.State;

namespace Simulturn.Bots.Catalog.Rules;

/// <summary>
/// Plays by fixed rules that it derives from the settings, no number is built in. A turn has
/// three phases: it moves its units, it works out what it lacks in the turn an order would
/// complete in (<see cref="Economy"/>), and it orders one need after the other, as much of it
/// as the engine allows (<see cref="Purchasing"/>). Where choices are equal it rolls dice with
/// its seed. It keeps only what spans turns: its memories, the target of its pioneer, its scout and the units the
/// opponents kept in its last fights with them.
/// </summary>
public sealed class RuleBot : IBot
{
    private readonly Random _random;
    private readonly RuleBotOptions _options;
    private ImmutableDictionary<Hexagon, HexagonMemory> _memories = ImmutableDictionary<Hexagon, HexagonMemory>.Empty;
    private Pioneer? _pioneer;
    private Scout? _scout;
    private Army _knownOpponents = Army.Empty;

    public RuleBot(int seed, RuleBotOptions? options = null)
    {
        _random = new Random(seed);
        _options = options ?? new RuleBotOptions();
    }

    public IReadOnlyDictionary<Hexagon, Command> GetCommands(PlayerGameState view)
    {
        _memories = FogOfWar.UpdateMemories(_memories, view);
        if (Compositions.SurvivorsOf(view.Report, view.PlayerId) is Army survivors)
        {
            _knownOpponents = survivors;
        }
        CommandsBuilder commands = new();
        if (Standing.IsDefeated(view.PlayerState))
        {
            return commands.ToImmutable();
        }

        Situation situation = new(view, _memories, _knownOpponents, _scout);
        if (_options.Scout)
        {
            _scout = Scouting.Move(situation, commands, _scout, _random);
        }
        _pioneer = DotMoves.Move(situation, commands, _pioneer, _random);
        ArmyMoves.Move(situation, commands, _options, _random);
        ImmutableArray<Need> needs = Economy.Needs(situation, commands, _pioneer, _random);
        Purchasing.Order(situation, needs, commands);
        return commands.ToImmutable();
    }
}
