using System.Collections.Immutable;
using Simulturn.Bots;
using Simulturn.Bots.Catalog;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;

namespace Simulturn.Web.Client.Map;

/// <summary>
/// A game between bots, played to its end to have states to look at: <paramref name="States"/>
/// holds the full state of every turn, the start first.
/// </summary>
public sealed record SampleGame(ImmutableArray<GameState> States, MatchResult Result)
{
    // The seeds only have to differ and stay the same from run to run, on every device.
    private static readonly int[] _botSeeds = [20261221, 4711, 1789, 31337];

    /// <summary>
    /// Plays the map with one bot of the catalog per seat, named in seat order.
    /// </summary>
    public static SampleGame Play(MapGeneratorOptions map, IReadOnlyList<string> botNames)
    {
        GameSettings settings = DefaultSettings.Create(map);
        ImmutableArray<string> seats = settings.SeatOrder();
        if (seats.Length != botNames.Count || seats.Length > _botSeeds.Length)
        {
            throw new ArgumentException($"The map has {seats.Length} seats, {botNames.Count} bots are named.", nameof(botNames));
        }

        Dictionary<string, IBot> bots = [];
        for (int seat = 0; seat < seats.Length; seat++)
        {
            string name = botNames[seat];
            bots[seats[seat]] = BotCatalog.All.First(entry => entry.Name == name).Create(_botSeeds[seat]);
        }

        ImmutableArray<GameState>.Builder states = ImmutableArray.CreateBuilder<GameState>();
        MatchResult result = Match.Play(settings, bots, new MatchLimits(), turn => states.Add(turn.State));
        return new SampleGame(states.ToImmutable(), result);
    }
}
