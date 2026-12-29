using System.Collections.Immutable;
using Simulturn.Bots;
using Simulturn.Bots.Catalog;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;
using Simulturn.Web.Client.Sheets;

namespace Simulturn.Web.Client.Sample;

/// <summary>
/// A game between bots, played to its end to have turns to look at, the placeholder for every
/// later game. It holds the whole game; a table gets the <see cref="Sheets"/> of one player.
/// </summary>
/// <param name="Turns">The full state and the report of every turn, the start first, so the place of a turn is its number.</param>
/// <param name="Submissions">
/// The commands every player handed in, by turn. The last turn has none: the game was over. Neither
/// has a player who is defeated.
/// </param>
public sealed record SampleGame(
    ImmutableArray<TurnResult> Turns,
    ImmutableDictionary<(ushort Turn, string PlayerId), ImmutableDictionary<Hexagon, Command>> Submissions,
    MatchResult Result)
{
    public int LastTurn => Turns.Length - 1;

    /// <summary>
    /// The game as the player has it, one sheet per turn.
    /// </summary>
    public ImmutableArray<PlayerSheet> Sheets(string playerId)
    {
        ImmutableArray<PlayerSheet>.Builder sheets = ImmutableArray.CreateBuilder<PlayerSheet>(Turns.Length);
        PlayerSheet? previous = null;
        foreach (TurnResult turn in Turns)
        {
            PlayerGameState view = FogOfWar.GetPlayerGameState(turn, playerId);
            previous = PlayerSheet.After(previous, view, Submissions.GetValueOrDefault((view.Turn, playerId), ImmutableDictionary<Hexagon, Command>.Empty));
            sheets.Add(previous);
        }
        return sheets.MoveToImmutable();
    }

    /// <summary>
    /// The game as the player has it while the turn is open: the sheets up to the turn, the last one
    /// without the orders that were given on it. A turn after the end is the last one.
    /// </summary>
    public ImmutableArray<PlayerSheet> SheetsAt(string playerId, int openTurn)
    {
        ImmutableArray<PlayerSheet> sheets = Sheets(playerId)[..(Math.Min(openTurn, LastTurn) + 1)];
        return sheets.SetItem(sheets.Length - 1, sheets[^1] with { Commands = ImmutableDictionary<Hexagon, Command>.Empty });
    }

    /// <summary>
    /// Plays the map with one bot of the catalog per seat, named in seat order. The seed of the map
    /// is the seed of the settings, so it gives the bots their dice too.
    /// </summary>
    /// <exception cref="ArgumentException">A name is not in the catalog, or the map has another number of seats.</exception>
    public static SampleGame Play(MapGeneratorOptions map, IReadOnlyList<string> botNames)
    {
        GameSettings settings = DefaultSettings.Create(map);
        var submissions = ImmutableDictionary.CreateBuilder<(ushort Turn, string PlayerId), ImmutableDictionary<Hexagon, Command>>();
        ImmutableDictionary<string, IBot> bots = Seating.Seat(settings, settings.PlayerIds, [.. botNames.Select(BotCatalog.Find)])
            .ToImmutableDictionary(
                seat => seat.Key,
                seat => (IBot)new RecordingBot(seat.Value, (view, commands) => submissions.Add((view.Turn, view.PlayerId), commands)));

        ImmutableArray<TurnResult>.Builder turns = ImmutableArray.CreateBuilder<TurnResult>();
        MatchResult result = Match.Play(settings, bots, new MatchLimits(), turns.Add);
        return new SampleGame(turns.ToImmutable(), submissions.ToImmutable(), result);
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
