using System.Collections.Immutable;
using Simulturn.Bots;
using Simulturn.Bots.Catalog;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;

namespace Simulturn.Web.Client.MapTool;

/// <summary>
/// A game between bots, played to its end to have states to look at: <paramref name="States"/>
/// holds the full state of every turn, the start first.
/// </summary>
public sealed record SampleGame(ImmutableArray<GameState> States, MatchResult Result)
{
    /// <summary>
    /// Plays the map with one bot of the catalog per seat, named in seat order. The seed of the map
    /// is the seed of the settings, so it gives the bots their dice too.
    /// </summary>
    /// <exception cref="ArgumentException">A name is not in the catalog, or the map has another number of seats.</exception>
    public static SampleGame Play(MapGeneratorOptions map, IReadOnlyList<string> botNames)
    {
        GameSettings settings = DefaultSettings.Create(map);
        ImmutableDictionary<string, IBot> bots = Seating.Seat(settings, settings.SeatOrder(), [.. botNames.Select(BotCatalog.Find)]);

        ImmutableArray<GameState>.Builder states = ImmutableArray.CreateBuilder<GameState>();
        MatchResult result = Match.Play(settings, bots, new MatchLimits(), turn => states.Add(turn.State));
        return new SampleGame(states.ToImmutable(), result);
    }
}
