using System.Collections.Immutable;
using Simulturn.Bots;
using Simulturn.Bots.Catalog;
using Simulturn.Core.Play;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Setup;
using Simulturn.Web.Client.Sheets;

namespace Simulturn.Web.Client.GameTable;

/// <summary>
/// A running game of one player against bots, held by the browser. It holds the whole game and hands
/// out the <see cref="Sheets"/> of the player and nothing else. The bots answer as soon as the player
/// hands in, so the next turn is open at once.
/// </summary>
public sealed class BotGame
{
    private readonly Game _game;
    private readonly string _playerId;
    private readonly ImmutableDictionary<string, IBot> _opponents;
    private readonly TimeProvider _clock;
    private long _openSince;
    private TimeSpan? _stoppedAt;

    private BotGame(Game game, string playerId, ImmutableDictionary<string, IBot> opponents, TimeProvider clock)
    {
        _game = game;
        _playerId = playerId;
        _opponents = opponents;
        _clock = clock;
        Sheets = [NextSheet(null)];
        StartClock();
    }

    /// <summary>The game as the player has it, one sheet per turn, the open one last.</summary>
    public ImmutableArray<PlayerSheet> Sheets { get; private set; }

    /// <summary>
    /// How long the open turn has been lying there. It starts anew with every turn, after the answer of
    /// the bots, and stands still once the game is over.
    /// </summary>
    public TimeSpan Time => _stoppedAt ?? _clock.GetElapsedTime(_openSince);

    /// <summary>
    /// A game on the map with one bot of the catalog per seat, named in seat order. The bots play it up
    /// to the open turn, then the player takes over the first seat. If the game ends before, it is over.
    /// </summary>
    /// <exception cref="ArgumentException">A name is not in the catalog, or the map has another number of seats.</exception>
    public static BotGame Start(MapGeneratorOptions map, IReadOnlyList<string> botNames, int openTurn, TimeProvider clock)
    {
        GameSettings settings = DefaultSettings.Create(map);
        string playerId = settings.PlayerIds[0];
        ImmutableDictionary<string, IBot> bots = Seating.Seat(settings, settings.PlayerIds, [.. botNames.Select(BotCatalog.Find)]);
        BotGame game = new(Game.Start(settings), playerId, bots.Remove(playerId), clock);

        // Two bots can play on forever, and the turn comes from an address.
        int from = Math.Min(openTurn, new MatchLimits().MaxTurns);
        while (game.Sheets.Length <= from && !game._game.Standing.IsGameOver)
        {
            PlayerSheet sheet = game.Sheets[^1];
            game.Enter(sheet with { Commands = bots[playerId].GetCommands(sheet.View).ToImmutableDictionary() });
            game.HandIn();
        }
        return game;
    }

    /// <summary>
    /// Puts the open sheet back with the orders that are on it now.
    /// </summary>
    public void Enter(PlayerSheet sheet)
    {
        Sheets = Sheets.SetItem(Sheets.Length - 1, sheet);
    }

    /// <summary>
    /// Hands in the open sheet as it is. The bots answer, and the sheet of the next turn is there.
    /// </summary>
    /// <exception cref="InvalidOperationException">The game does not take the sheet: the game is over, or a sheet holds commands that are not valid.</exception>
    public void HandIn()
    {
        PlayerSheet sheet = Sheets[^1];
        SubmissionAnswer answer = _game.Submit(_playerId, sheet.View.Turn, sheet.Commands);
        if (answer.Value is not Accepted)
        {
            throw new InvalidOperationException($"Turn {sheet.View.Turn} was not taken: {answer}.");
        }

        TimeSpan time = Time;
        Match.SubmitBots(_game, _opponents);
        Sheets = Sheets.Add(NextSheet(sheet));
        if (_game.Standing.IsGameOver)
        {
            _stoppedAt = time;
        }
        else
        {
            StartClock();
        }
    }

    private void StartClock() => _openSince = _clock.GetTimestamp();

    private PlayerSheet NextSheet(PlayerSheet? previous)
    {
        return PlayerSheet.After(previous, _game.View(_playerId), ImmutableDictionary<Hexagon, Command>.Empty);
    }
}
