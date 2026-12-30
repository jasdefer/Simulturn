using System.Collections.Immutable;
using Simulturn.Bots;
using Simulturn.Bots.Catalog;
using Simulturn.Core.Play;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Setup;
using Simulturn.Web.Client.Computing;
using Simulturn.Web.Client.Sample;
using Simulturn.Web.Client.Sheets;

namespace Simulturn.Web.Client.GameTable;

/// <summary>
/// A running game of one player against bots, held by the browser. It holds the whole game and hands
/// out the <see cref="Sheets"/> of the player and nothing else. The player hands in and awaits the next
/// sheet, however long the bots take for their answer.
/// </summary>
public sealed class BotGame
{
    private readonly Game _game;
    private readonly string _playerId;
    private readonly ImmutableDictionary<string, IBot> _opponents;
    private readonly TimeProvider _clock;
    private long _openSince;
    private TimeSpan? _stoppedAt = TimeSpan.Zero;

    private BotGame(Game game, string playerId, ImmutableDictionary<string, IBot> opponents, TimeProvider clock)
    {
        _game = game;
        _playerId = playerId;
        _opponents = opponents;
        _clock = clock;
    }

    /// <summary>The game as the player has it, one sheet per turn, the open one last.</summary>
    public ImmutableArray<PlayerSheet> Sheets { get; private set; } = [];

    /// <summary>
    /// Whether the player has handed in the open sheet and awaits the answer of the bots. Until the next
    /// sheet is there nothing can be entered.
    /// </summary>
    public bool IsHandedIn { get; private set; }

    /// <summary>
    /// How long the open turn has been lying there. It stands still while the bots answer, starts anew
    /// with the next turn, and does not start again once the game is over.
    /// </summary>
    public TimeSpan Time => _stoppedAt ?? _clock.GetElapsedTime(_openSince);

    /// <summary>
    /// A game on the map with one bot of the catalog per seat, named in seat order. The bots play it up
    /// to the turn to take over at, then the player has the first seat. If the game ends before, it is over;
    /// if the match of the bots ends undecided (<see cref="MatchLimits"/>), the player takes over there.
    /// </summary>
    /// <exception cref="ArgumentException">A name is not in the catalog, or the map has another number of seats.</exception>
    public static Task<BotGame> Start(MapGeneratorOptions map, IReadOnlyList<string> botNames, int takeOverTurn, TimeProvider clock)
    {
        return LongComputation.Run(() => PlayUpTo(map, botNames, takeOverTurn, clock), clock);
    }

    private static BotGame PlayUpTo(MapGeneratorOptions map, IReadOnlyList<string> botNames, int takeOverTurn, TimeProvider clock)
    {
        GameSettings settings = DefaultSettings.Create(map);
        string playerId = settings.PlayerIds[0];
        ImmutableDictionary<string, IBot> bots = Seating.Seat(settings, settings.PlayerIds, [.. botNames.Select(BotCatalog.Find)]);
        Game game = Game.Start(settings);
        BotGame running = new(game, playerId, bots.Remove(playerId), clock);

        // Until then a bot sits there and orders on the sheets as the player does later.
        IBot substitute = new RecordingBot(bots[playerId], (_, commands) => running.Enter(running.Sheets[^1] with { Commands = commands }));
        MatchLimits limits = new();
        Match.Play(game, bots.SetItem(playerId, substitute), limits with { MaxTurns = (ushort)Math.Min(takeOverTurn, limits.MaxTurns) }, _ => running.AddSheet());

        running.StartClock();
        return running;
    }

    /// <summary>
    /// Puts the open sheet back with the orders that are on it now.
    /// </summary>
    /// <exception cref="InvalidOperationException">The sheet is handed in.</exception>
    public void Enter(PlayerSheet sheet)
    {
        if (IsHandedIn)
        {
            throw new InvalidOperationException($"Turn {sheet.View.Turn} is handed in, nothing can be entered on it.");
        }
        Sheets = Sheets.SetItem(Sheets.Length - 1, sheet);
    }

    /// <summary>
    /// Hands in the open sheet as it is. Once the bots have answered the sheet of the next turn is there.
    /// A defeated player has nothing to hand in: the bots that are left play the turn among themselves.
    /// </summary>
    /// <exception cref="InvalidOperationException">The game is over, the sheet is handed in already, or it holds commands that are not valid.</exception>
    public async Task HandIn()
    {
        PlayerSheet sheet = Sheets[^1];
        if (IsHandedIn)
        {
            throw new InvalidOperationException($"Turn {sheet.View.Turn} is handed in already.");
        }
        if (_game.Standing.IsGameOver)
        {
            throw new InvalidOperationException($"The game is over since turn {sheet.View.Turn}, nothing can be handed in.");
        }
        if (_game.Standing.TakesOrders(_playerId))
        {
            SubmissionAnswer answer = _game.Submit(_playerId, sheet.View.Turn, sheet.Commands);
            if (answer.Value is not Accepted)
            {
                throw new InvalidOperationException($"Turn {sheet.View.Turn} was not taken: {answer}.");
            }
        }

        _stoppedAt = Time;
        IsHandedIn = true;
        await LongComputation.Run(() => Match.SubmitBots(_game, _opponents), _clock);
        IsHandedIn = false;
        AddSheet();
        StartClock();
    }

    // The sheet of the turn the game stands at now.
    private void AddSheet()
    {
        Sheets = Sheets.Add(PlayerSheet.After(Sheets.LastOrDefault(), _game.View(_playerId), ImmutableDictionary<Hexagon, Command>.Empty));
    }

    private void StartClock()
    {
        if (!_game.Standing.IsGameOver)
        {
            _openSince = _clock.GetTimestamp();
            _stoppedAt = null;
        }
    }
}
