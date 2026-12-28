using System.Collections.Immutable;
using Simulturn.Bots;
using Simulturn.Bots.Catalog;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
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
    /// What the player ordered on the sheet of a turn, read from the report of the next one. The
    /// last turn has no orders: the game was over.
    /// </summary>
    public ImmutableDictionary<Hexagon, Command> Commands(int turn, string playerId)
    {
        CommandsBuilder commands = new();
        if (turn == LastTurn)
        {
            return commands.ToImmutable();
        }

        PlayerActivityReport activity = Turns[turn + 1].Report.Activities[playerId];
        foreach ((Hexagon hexagon, Army training) in activity.TrainingOrders)
        {
            commands.Train(hexagon, training);
        }
        foreach ((Hexagon hexagon, Compound construction) in activity.ConstructionOrders)
        {
            commands.Construct(hexagon, construction);
        }
        foreach ((Hexagon hexagon, ResearchOrderReport research) in activity.ResearchOrders)
        {
            commands.Research(hexagon, research.Upgrade);
        }
        foreach (MovementReport movement in activity.Movements)
        {
            commands.Move(movement.Origin, movement.Destination, movement.Army);
        }
        return commands.ToImmutable();
    }

    /// <summary>
    /// Plays the map with one bot of the catalog per seat, named in seat order. The seed of the map
    /// is the seed of the settings, so it gives the bots their dice too.
    /// </summary>
    /// <exception cref="ArgumentException">A name is not in the catalog, or the map has another number of seats.</exception>
    public static SampleGame Play(MapGeneratorOptions map, IReadOnlyList<string> botNames)
    {
        GameSettings settings = DefaultSettings.Create(map);
        ImmutableDictionary<string, IBot> bots = Seating.Seat(settings, settings.PlayerIds, [.. botNames.Select(BotCatalog.Find)]);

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
