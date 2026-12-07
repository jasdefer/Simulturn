namespace Simulturn.Bots.Catalog.Rules;

/// <summary>
/// The stance of the <see cref="RuleBot"/>: values without a right answer, only tempo and risk,
/// which the arena measures. A variant is another set of these values and its own line in the
/// <see cref="BotCatalog"/>.
/// </summary>
public sealed record RuleBotOptions
{
    /// <summary>
    /// The share of its units an army must keep, as far as the bot can tell, before it
    /// attacks.
    /// </summary>
    public double AttackSurvivorShare { get; init; } = 0.5;

    /// <summary>
    /// Whether a dot watches the buildings of an opponent (<see cref="Scouting"/>).
    /// </summary>
    public bool Scout { get; init; }

    /// <summary>
    /// The order in which the targets get an army.
    /// </summary>
    public TargetOrder TargetOrder { get; init; } = TargetOrder.Fixed;
}
