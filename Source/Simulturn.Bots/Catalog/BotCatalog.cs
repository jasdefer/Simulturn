using Simulturn.Bots.Catalog.Rules;
using Simulturn.Bots.Catalog.Search;

namespace Simulturn.Bots.Catalog;

/// <summary>
/// All bots there are. A new bot is a class and a line here; a variant of a bot with other
/// parameters is another line with its own name.
/// </summary>
public static class BotCatalog
{
    public static ImmutableArray<BotEntry> All { get; } =
    [
        new BotEntry("idle", _ => new IdleBot()),
        new BotEntry("random", seed => new RandomBot(seed)),
        new BotEntry("rules", seed => new RuleBot(seed)),
        new BotEntry("rules-matter", seed => new RuleBot(seed, new RuleBotOptions() { TargetOrder = TargetOrder.Matter })),
        new BotEntry("rules-scout", seed => new RuleBot(seed, new RuleBotOptions() { Scout = true })),
        new BotEntry("search", _ => new SearchBot()),
        new BotEntry("strategist", _ => new StrategistBot())
    ];

    /// <summary>
    /// The bot of the catalog with the name.
    /// </summary>
    /// <exception cref="ArgumentException">No bot has the name.</exception>
    public static BotEntry Find(string name)
    {
        return All.FirstOrDefault(entry => entry.Name == name)
            ?? throw new ArgumentException($"There is no bot named '{name}'. Known: {string.Join(", ", All.Select(entry => entry.Name))}.", nameof(name));
    }
}
