namespace Simulturn.Core.Rules.Model.Upgrades;

/// <summary>
/// One upgrade of the rules: its levels. An upgrade belongs to a player, not to a single unit or
/// building. What it acts on is part of the effect of a level (<see cref="UpgradeEffect"/>).
/// </summary>
public sealed record UpgradeDefinition
{
    /// <summary>
    /// The levels in the order they are researched. A level of 1 is the first entry, at index 0.
    /// </summary>
    public required ImmutableArray<UpgradeLevel> Levels { get; init; }
}
