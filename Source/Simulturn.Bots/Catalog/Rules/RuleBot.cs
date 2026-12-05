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
/// its seed. It keeps only what spans turns: its memories and the target of its pioneer.
/// </summary>
public sealed class RuleBot : IBot
{
    private readonly Random _random;
    private ImmutableDictionary<Hexagon, HexagonMemory> _memories = ImmutableDictionary<Hexagon, HexagonMemory>.Empty;
    private Pioneer? _pioneer;

    public RuleBot(int seed)
    {
        _random = new Random(seed);
    }

    public IReadOnlyDictionary<Hexagon, Command> GetCommands(PlayerGameState view)
    {
        _memories = FogOfWar.UpdateMemories(_memories, view);
        CommandsBuilder commands = new();
        if (Standing.IsDefeated(view.PlayerState))
        {
            return commands.ToImmutable();
        }

        Situation situation = new(view, _memories);
        _pioneer = DotMoves.Move(situation, commands, _pioneer, _random);
        ImmutableArray<Need> needs = Economy.Needs(situation, commands, _pioneer);
        Purchasing.Order(situation, needs, commands);
        return commands.ToImmutable();
    }
}
