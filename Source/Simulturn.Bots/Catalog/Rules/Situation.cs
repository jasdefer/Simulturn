using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Extensions;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Bots.Catalog.Rules;

/// <summary>
/// What the <see cref="RuleBot"/> owns and where it stands at the start of a turn, read by every
/// phase. Where a value depends on the commands entered so far, it takes them.
/// </summary>
internal sealed class Situation
{
    private static readonly IReadOnlyDictionary<Hexagon, Command> _noCommands = ImmutableDictionary<Hexagon, Command>.Empty;

    public Situation(PlayerGameState view)
    {
        View = view;
        Home = Settings.HexagonSettings
            .Where(x => x.Value.PlayerInitialization?.StartingPlayerId == view.PlayerId)
            .Select(x => x.Key)
            .Order()
            .First();
        Income = Harvest.Forecast(view, _noCommands);
    }

    public PlayerGameState View { get; }

    public GameSettings Settings => View.GameSettings;

    public PlayerState Player => View.PlayerState;

    /// <summary>
    /// The hexagon the player started on. Its buildings stand there.
    /// </summary>
    public Hexagon Home { get; }

    /// <summary>
    /// The income of the turn per hexagon, before any order.
    /// </summary>
    public ImmutableDictionary<Hexagon, IncomeReport> Income { get; }

    /// <summary>
    /// Where an army waits without a target: the own hexagon with buildings that lies in the
    /// middle of all of them, nearest to all the others. Ties go to the one with more buildings.
    /// </summary>
    public Hexagon Position()
    {
        List<Hexagon> fields = [.. Player.Compounds.Keys.Order()];
        if (fields.Count == 0)
        {
            return Home;
        }
        return fields
            .OrderBy(x => fields.Sum(x.DistanceTo))
            .ThenByDescending(x => Player.Compounds[x].Sum())
            .First();
    }

    /// <summary>
    /// The hexagons with own buildings, standing or pending.
    /// </summary>
    public IEnumerable<Hexagon> BuildingSites()
    {
        return Player.Compounds.Keys.Union(Player.Constructions.Keys.Select(x => x.Hexagon)).Order();
    }

    /// <summary>
    /// All own buildings, standing, pending and ordered this turn.
    /// </summary>
    public Compound AllBuildings(CommandsBuilder commands)
    {
        return BuildingSites().Select(x => Buildings(x, commands)).Sum();
    }

    /// <summary>
    /// The own buildings on the hexagon, standing, pending and ordered this turn.
    /// </summary>
    public Compound Buildings(Hexagon hexagon, CommandsBuilder commands)
    {
        return Player.Compounds.GetValueOrDefault(hexagon) + Constructions(hexagon, commands);
    }

    /// <summary>
    /// The own constructions on the hexagon, pending and ordered this turn. Each keeps a dot busy.
    /// </summary>
    public Compound Constructions(Hexagon hexagon, CommandsBuilder commands)
    {
        return Player.Constructions.On(hexagon) + commands.On(hexagon).Construction;
    }

    /// <summary>
    /// The own army that stays on the hexagon after the movements entered so far.
    /// </summary>
    public Army Staying(Hexagon hexagon, CommandsBuilder commands)
    {
        return Player.Armies.GetValueOrDefault(hexagon) - commands.On(hexagon).Movements.Select(x => x.Army).Sum();
    }

    /// <summary>
    /// The own dots the hexagon will have: the ones that stay, the ones in training and the ones
    /// on their way there.
    /// </summary>
    public int Dots(Hexagon hexagon, CommandsBuilder commands)
    {
        int arriving = commands.Commands.Values
            .SelectMany(x => x.Movements)
            .Where(x => x.Destination == hexagon)
            .Sum(x => x.Army.Dot);
        return Staying(hexagon, commands).Dot + Player.Trainings.On(hexagon).Dot + commands.On(hexagon).Training.Dot + arriving;
    }

    /// <summary>
    /// The hexagon nearest to the origin; equal ones are rolled. Null without a hexagon.
    /// </summary>
    public static Hexagon? Nearest(IEnumerable<Hexagon> hexagons, Hexagon origin, Random random)
    {
        List<Hexagon> candidates = [.. hexagons.Order()];
        if (candidates.Count == 0)
        {
            return null;
        }
        int distance = candidates.Min(origin.DistanceTo);
        List<Hexagon> nearest = [.. candidates.Where(x => origin.DistanceTo(x) == distance)];
        return nearest[random.Next(nearest.Count)];
    }
}
