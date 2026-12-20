using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Extensions;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Core.Assessment;

/// <summary>
/// What a player knows from all its views so far, and nothing it guesses: per hexagon what was
/// last seen there, each with the turn of the sighting, the fighting units every opponent kept in
/// its last fight with the player, and the upgrades of every opponent that are known: the start
/// upgrades from the settings and what a fight laid open. A client carries it from turn to turn
/// with <see cref="After"/>, as it carries its memories.
/// </summary>
public sealed record Knowledge
{
    public required GameSettings Settings { get; init; }

    public required string PlayerId { get; init; }

    /// <summary>
    /// What the player last saw on every hexagon, see <see cref="FogOfWar.UpdateMemories"/>.
    /// </summary>
    public required ImmutableDictionary<Hexagon, HexagonMemory> Memories { get; init; }

    /// <summary>
    /// The fighting units every opponent kept in its last fight with the player, keyed by player
    /// id, without dots and without neutral armies. An opponent that never fought the player has
    /// no entry.
    /// </summary>
    public required ImmutableDictionary<string, Army> LastSurvivors { get; init; }

    /// <summary>
    /// The upgrade levels of every opponent that its fights with the player laid open, keyed by
    /// player id; see <see cref="UpgradesOf"/> for all that is known.
    /// </summary>
    public required ImmutableDictionary<string, ImmutableDictionary<Upgrade, byte>> ShownUpgrades { get; init; }

    /// <summary>
    /// The knowledge after the view: the previous knowledge, null at the start of the game, with
    /// what the view shows.
    /// </summary>
    public static Knowledge After(Knowledge? previous, PlayerGameState view)
    {
        if (previous is not null && previous.PlayerId != view.PlayerId)
        {
            throw new ArgumentException($"The knowledge of '{previous.PlayerId}' cannot take the view of '{view.PlayerId}'.", nameof(view));
        }
        ImmutableDictionary<string, Army> survivors = previous?.LastSurvivors ?? ImmutableDictionary<string, Army>.Empty;
        ImmutableDictionary<string, ImmutableDictionary<Upgrade, byte>> shown = previous?.ShownUpgrades ?? ImmutableDictionary<string, ImmutableDictionary<Upgrade, byte>>.Empty;
        foreach ((string opponent, Army kept) in SurvivorsOf(view.Report, view.PlayerId))
        {
            survivors = survivors.SetItem(opponent, kept);
        }
        foreach (FightReport fight in view.Report.Fights.Values)
        {
            foreach ((string opponent, ImmutableDictionary<Upgrade, byte> levels) in fight.UpgradeLevels.Where(x => IsOpponent(x.Key, view.PlayerId)))
            {
                shown = shown.SetItem(opponent, Highest(shown.GetValueOrDefault(opponent), levels));
            }
        }
        return new Knowledge()
        {
            Settings = view.GameSettings,
            PlayerId = view.PlayerId,
            Memories = FogOfWar.UpdateMemories(previous?.Memories ?? ImmutableDictionary<Hexagon, HexagonMemory>.Empty, view),
            LastSurvivors = survivors,
            ShownUpgrades = shown
        };
    }

    /// <summary>
    /// The matter left on the hexagon as last seen; never seen, what the map started with.
    /// </summary>
    public Known<int> Matter(Hexagon hexagon)
    {
        if (Memories.GetValueOrDefault(hexagon) is { } memory)
        {
            return new Known<int>(memory.Static.RemainingMatter, memory.Static.Turn);
        }
        return new Known<int>(Settings.HexagonSettings[hexagon].Matter, null);
    }

    /// <summary>
    /// The buildings of every opponent on the hexagon as last seen, keyed by player id; never
    /// seen, the start buildings of an opponent who starts there.
    /// </summary>
    public Known<ImmutableDictionary<string, Compound>> Buildings(Hexagon hexagon)
    {
        if (Memories.GetValueOrDefault(hexagon) is { } memory)
        {
            return new Known<ImmutableDictionary<string, Compound>>(memory.Static.OpponentCompounds, memory.Static.Turn);
        }
        ImmutableDictionary<string, Compound> start = ImmutableDictionary<string, Compound>.Empty;
        if (OpponentStart(hexagon) is { } opponent && !opponent.InitialCompound.IsEmpty)
        {
            start = start.Add(opponent.StartingPlayerId, opponent.InitialCompound);
        }
        return new Known<ImmutableDictionary<string, Compound>>(start, null);
    }

    /// <summary>
    /// The number of units of everybody else on the hexagon as last seen, keyed by player id, a
    /// neutral army under <see cref="Neutral.Id"/>; never seen with its units, the neutral army
    /// and the start army of an opponent who starts there.
    /// </summary>
    public Known<ImmutableDictionary<string, int>> Units(Hexagon hexagon)
    {
        if (Memories.GetValueOrDefault(hexagon)?.Units is { } units)
        {
            return new Known<ImmutableDictionary<string, int>>(units.OpponentUnitCounts, units.Turn);
        }
        HexagonSettings hexagonSettings = Settings.HexagonSettings[hexagon];
        ImmutableDictionary<string, int> start = ImmutableDictionary<string, int>.Empty;
        if (!hexagonSettings.NeutralArmy.IsEmpty)
        {
            start = start.Add(Neutral.Id, hexagonSettings.NeutralArmy.Total);
        }
        if (OpponentStart(hexagon) is { } opponent && !opponent.InitialArmy.IsEmpty)
        {
            start = start.Add(opponent.StartingPlayerId, opponent.InitialArmy.Total);
        }
        return new Known<ImmutableDictionary<string, int>>(start, null);
    }

    /// <summary>
    /// The turn the hexagon was last seen in, or null if never.
    /// </summary>
    public ushort? LastSeen(Hexagon hexagon)
    {
        return Memories.GetValueOrDefault(hexagon)?.Static.Turn;
    }

    /// <summary>
    /// The upgrade levels of the opponent that are known: the start upgrades of the settings,
    /// which are open to all players, and the levels its fights with the player laid open.
    /// </summary>
    public ImmutableDictionary<Upgrade, byte> UpgradesOf(string opponent)
    {
        return Highest(UpgradeRules.StartLevels(Settings, opponent), ShownUpgrades.GetValueOrDefault(opponent));
    }

    /// <summary>
    /// The fighting units every opponent kept in the fights of the turn, as far as the report
    /// shows them. Only an opponent that fought has an entry; a neutral army is no opponent.
    /// </summary>
    public static ImmutableDictionary<string, Army> SurvivorsOf(PlayerTurnReport report, string playerId)
    {
        Dictionary<string, Army> survivors = [];
        foreach (FightReport fight in report.Fights.Values)
        {
            foreach ((string opponent, Army army) in fight.Armies.Where(x => IsOpponent(x.Key, playerId)))
            {
                survivors[opponent] = survivors.GetValueOrDefault(opponent) + ((army - fight.Losses.GetValueOrDefault(opponent)) with { Dot = 0 });
            }
        }
        return survivors.ToImmutableDictionary();
    }

    private (string StartingPlayerId, Army InitialArmy, Compound InitialCompound)? OpponentStart(Hexagon hexagon)
    {
        return Settings.HexagonSettings[hexagon].PlayerInitialization is { } start && start.StartingPlayerId != PlayerId ? start : null;
    }

    private static bool IsOpponent(string id, string playerId)
    {
        return id != playerId && id != Neutral.Id;
    }

    /// <summary>
    /// The higher level of every upgrade: a level never falls.
    /// </summary>
    private static ImmutableDictionary<Upgrade, byte> Highest(ImmutableDictionary<Upgrade, byte>? first, ImmutableDictionary<Upgrade, byte>? second)
    {
        ImmutableDictionary<Upgrade, byte> highest = first ?? ImmutableDictionary<Upgrade, byte>.Empty;
        foreach ((Upgrade upgrade, byte level) in second ?? ImmutableDictionary<Upgrade, byte>.Empty)
        {
            if (level > highest.GetValueOrDefault(upgrade))
            {
                highest = highest.SetItem(upgrade, level);
            }
        }
        return highest;
    }
}
