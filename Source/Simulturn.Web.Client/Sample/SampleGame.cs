using System.Collections.Immutable;
using Simulturn.Bots;
using Simulturn.Bots.Catalog;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;

namespace Simulturn.Web.Client.Sample;

/// <summary>
/// A game between bots, played to its end to have turns to look at, the placeholder for every
/// later game: <paramref name="Turns"/> holds the full state and the report of every turn, the
/// start first, so the place of a turn is its number.
/// </summary>
public sealed record SampleGame(ImmutableArray<TurnResult> Turns, MatchResult Result)
{
    public int LastTurn => Turns.Length - 1;

    /// <summary>
    /// What the player sees of a turn: the cut of its state and its report.
    /// </summary>
    public PlayerGameState View(int turn, string playerId) => FogOfWar.GetPlayerGameState(Turns[turn], playerId);

    /// <summary>
    /// Plays the map with one bot of the catalog per seat, named in seat order. The seed of the map
    /// is the seed of the settings, so it gives the bots their dice too.
    /// </summary>
    /// <exception cref="ArgumentException">A name is not in the catalog, or the map has another number of seats.</exception>
    public static SampleGame Play(MapGeneratorOptions map, IReadOnlyList<string> botNames)
    {
        GameSettings settings = DefaultSettings.Create(map);
        ImmutableDictionary<string, IBot> bots = Seating.Seat(settings, settings.SeatOrder(), [.. botNames.Select(BotCatalog.Find)]);

        ImmutableArray<TurnResult>.Builder turns = ImmutableArray.CreateBuilder<TurnResult>();
        MatchResult result = Match.Play(settings, bots, new MatchLimits(), turns.Add);
        return new SampleGame(turns.ToImmutable(), result);
    }

    /// <summary>
    /// Plays like <see cref="Play"/>, but lets the browser draw first: the game blocks its only
    /// thread, so whatever the page shows meanwhile has to be on the screen before it starts.
    /// </summary>
    public static async Task<SampleGame> PlayAfterDrawing(MapGeneratorOptions map, IReadOnlyList<string> botNames)
    {
        await Task.Delay(50);
        return Play(map, botNames);
    }
}
