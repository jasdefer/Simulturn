using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Setup;
using Simulturn.Test.Common;

namespace Simulturn.Bots.Test;

/// <summary>
/// The smallest game with a way between the players: 5 hexagons in a line, the players on its ends.
/// </summary>
internal static class LineGame
{
    public const string Player = BotGame.Player;
    public const string Opponent = BotGame.Opponent;
    public static readonly Hexagon Start = new(-2, 0);
    public static readonly Hexagon Next = new(-1, 0);
    public static readonly Hexagon Center = new(0, 0);
    public static readonly Hexagon OpponentNext = new(1, 0);
    public static readonly Hexagon OpponentStart = new(2, 0);

    public static GameSettings Create(Army army, Army opponentArmy, int matter = 10000, int startMatter = 0, int centerMatter = 0)
    {
        return TestSettings.Create(
            Maps.Line(-2, 2)
                .SetItem(Start, Maps.Start(Player, matter, army))
                .SetItem(Center, Maps.Hexagon(centerMatter))
                .SetItem(OpponentStart, Maps.Start(Opponent, matter, opponentArmy)),
            startMatter);
    }

    /// <summary>
    /// The state after a turn in which nothing is ordered but the movements.
    /// </summary>
    public static GameState After(GameState state, params (string PlayerId, Hexagon Origin, Hexagon Destination, Army Army)[] movements)
    {
        return state.AfterTurn(movements
            .GroupBy(x => x.PlayerId)
            .ToDictionary(x => x.Key, x => (IReadOnlyDictionary<Hexagon, Command>)x.ToDictionary(
                y => y.Origin,
                y => new Command() { Movements = [new MovementOrder() { Destination = y.Destination, Army = y.Army }] })));
    }

    /// <summary>
    /// Where the fighting units of the hexagon are sent, null if they stay.
    /// </summary>
    public static Hexagon? Destination(IReadOnlyDictionary<Hexagon, Command> commands, Hexagon origin)
    {
        return commands.TryGetValue(origin, out Command? command)
            ? command.Movements.Where(x => x.Army.Total > x.Army.Dot).Select(x => (Hexagon?)x.Destination).SingleOrDefault()
            : null;
    }
}
