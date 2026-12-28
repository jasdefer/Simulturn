namespace Simulturn.Core.Rules.Model.Commands;

public sealed record Command
{
    public Compound Construction { get; init; } = Compound.Empty;
    public ImmutableArray<MovementOrder> Movements { get; init; } = [];
    public Army Training { get; init; } = Army.Empty;
    public Upgrade? Research { get; init; }

    /// <summary>
    /// Whether nothing is ordered.
    /// </summary>
    public bool IsEmpty => Training.IsEmpty && Construction.IsEmpty && Movements.IsEmpty && Research is null;

    public static Dictionary<Hexagon, Command> Create(params (Hexagon hexagon, Command command)[] commands)
    {
        return commands.ToDictionary(x => x.hexagon, x => x.command);
    }
}
