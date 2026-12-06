using Simulturn.Core.Engine;
using Simulturn.Core.Extensions;
using Simulturn.Core.Model;
using Simulturn.Core.Model.Commands;
using Simulturn.Core.Model.Report;
using Simulturn.Core.Model.State;

namespace Simulturn.Bots.Catalog.Rules;

/// <summary>
/// What the <see cref="RuleBot"/> knows at the start of a turn, worked out once and read by
/// every phase. Where a value depends on the commands entered so far, it takes them.
/// </summary>
internal sealed class Situation
{
    private static readonly IReadOnlyDictionary<Hexagon, Command> _noCommands = ImmutableDictionary<Hexagon, Command>.Empty;
    private readonly ImmutableDictionary<Hexagon, HexagonMemory> _memories;

    public Situation(PlayerGameState view, ImmutableDictionary<Hexagon, HexagonMemory> memories, Army knownOpponents, Scout? scout)
    {
        View = view;
        Scout = scout;
        KnownOpponents = knownOpponents;
        _memories = memories;
        Home = Ordered(Settings.HexagonSettings
                .Where(x => x.Value.PlayerInitialization?.StartingPlayerId == view.PlayerId)
                .Select(x => x.Key))
            .First();
        Income = Harvest.Forecast(view, _noCommands);
        OpponentTrainingSlots = Occupancy.TrainingSlots(Settings.HexagonSettings.Keys.Select(KnownBuildings).Sum()) with { Dot = 0 };
    }

    /// <summary>
    /// The scout at the start of the turn, if the bot keeps one. Where it holds its post, its dot
    /// is nobody else's.
    /// </summary>
    public Scout? Scout { get; }

    /// <summary>
    /// The fighting units the opponents kept in the last fights with the player.
    /// </summary>
    public Army KnownOpponents { get; }

    /// <summary>
    /// The fighting units the known training buildings of the opponents train at once.
    /// </summary>
    public Army OpponentTrainingSlots { get; }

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
    /// The matter left on the hexagon as far as the player knows: what is in sight, else what was
    /// last seen, else what the map started with.
    /// </summary>
    public int KnownMatter(Hexagon hexagon)
    {
        return View.Observations.GetValueOrDefault(hexagon)?.RemainingMatter
            ?? _memories.GetValueOrDefault(hexagon)?.Static.RemainingMatter
            ?? Settings.HexagonSettings[hexagon].Matter;
    }

    /// <summary>
    /// The buildings of the opponents on the hexagon when it was last seen. A hexagon never seen
    /// holds what the map started with.
    /// </summary>
    public Compound KnownBuildings(Hexagon hexagon)
    {
        if (_memories.GetValueOrDefault(hexagon) is { } memory)
        {
            return memory.Static.OpponentCompounds.Values.Sum();
        }
        return Settings.HexagonSettings[hexagon].PlayerInitialization is { } start && start.StartingPlayerId != View.PlayerId
            ? start.InitialCompound
            : Compound.Empty;
    }

    /// <summary>
    /// The units of everybody else on the hexagon when it was last seen. A hexagon never seen
    /// holds what the map started with: a neutral army or the start army of an opponent.
    /// </summary>
    public int KnownUnits(Hexagon hexagon)
    {
        if (_memories.GetValueOrDefault(hexagon)?.Units is { } units)
        {
            return units.OpponentUnitCounts.Values.Sum();
        }
        HexagonSettings hexagonSettings = Settings.HexagonSettings[hexagon];
        int startUnits = hexagonSettings.PlayerInitialization is { } start && start.StartingPlayerId != View.PlayerId ? start.InitialArmy.Total : 0;
        return hexagonSettings.NeutralArmy.Total + startUnits;
    }

    /// <summary>
    /// The turn the hexagon was last seen, or null if never.
    /// </summary>
    public int? LastSeen(Hexagon hexagon)
    {
        return _memories.GetValueOrDefault(hexagon)?.Static.Turn;
    }

    /// <summary>
    /// The neutral army on the hexagon. It never moves and has no upgrades, so the settings tell
    /// its types; once units of it have fallen, the ones left are taken in the same proportions.
    /// </summary>
    public Army NeutralArmy(Hexagon hexagon)
    {
        Army start = Settings.HexagonSettings[hexagon].NeutralArmy;
        if (_memories.GetValueOrDefault(hexagon)?.Units is not { } units)
        {
            return start;
        }
        return FightForecast.Slice(start, units.OpponentUnitCounts.GetValueOrDefault(Neutral.Id));
    }

    /// <summary>
    /// The units of opponents that can stand on the hexagon at the end of the turn: an opponent
    /// can always move. Everything seen this turn within reach counts, its types unknown, so with
    /// the longest range of any type. Out of sight, what was last seen on the hexagon counts too,
    /// and a hexagon never seen holds the start army of an opponent.
    /// </summary>
    public Opponents OpponentsReaching(Hexagon hexagon)
    {
        Army ranges = Movement.Range(Settings);
        int range = Enum.GetValues<Unit>().Max(x => (int)ranges[x]);
        Opponents reaching = default;
        foreach ((Hexagon seen, HexagonObservation observation) in View.Observations.Where(x => x.Key.DistanceTo(hexagon) <= range))
        {
            reaching += Harvesting(seen, Opponents(observation.OpponentUnitCounts));
        }
        if (View.Observations.GetValueOrDefault(hexagon)?.Visibility is Visibility.Visible or Visibility.Occupied)
        {
            return reaching;
        }
        if (_memories.GetValueOrDefault(hexagon)?.Units is { } units)
        {
            return reaching + Harvesting(hexagon, Opponents(units.OpponentUnitCounts));
        }
        if (Settings.HexagonSettings[hexagon].PlayerInitialization is { } start && start.StartingPlayerId != View.PlayerId)
        {
            return reaching + new Opponents(start.InitialArmy.Total - start.InitialArmy.Dot, start.InitialArmy.Dot);
        }
        return reaching;
    }

    /// <summary>
    /// Units of opponents on a hexagon: where an opponent has a plane and matter is left, as many
    /// of them as harvest there are taken for dots, the rest for fighting units.
    /// </summary>
    private Opponents Harvesting(Hexagon hexagon, int units)
    {
        int dots = KnownBuildings(hexagon).Plane > 0 && KnownMatter(hexagon) > 0 ? Math.Min(units, Capacity(hexagon)) : 0;
        return new Opponents(units - dots, dots);
    }

    /// <summary>
    /// Where an army waits without a target: the own hexagon with buildings that lies in the
    /// middle of all of them, nearest to all the others. Ties go to the one with more buildings.
    /// </summary>
    public Hexagon Position()
    {
        List<Hexagon> fields = [.. Ordered(Player.Compounds.Keys)];
        if (fields.Count == 0)
        {
            return Home;
        }
        return fields
            .OrderBy(x => fields.Sum(x.DistanceTo))
            .ThenByDescending(x => Player.Compounds[x].Sum())
            .First();
    }

    private static int Opponents(ImmutableDictionary<string, int> unitCounts)
    {
        return unitCounts.Where(x => x.Key != Neutral.Id).Sum(x => x.Value);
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
    /// The dots that harvest on the hexagon at most.
    /// </summary>
    public int Capacity(Hexagon hexagon)
    {
        return Harvest.Capacity(Settings, hexagon).Dot;
    }

    /// <summary>
    /// The harvesters worth training on the hexagon: as many as harvest there, but only while
    /// every one of them harvests at least its price before the hexagon runs out.
    /// </summary>
    public int WorthwhileHarvesters(Hexagon hexagon)
    {
        int price = Costs.Training(Settings, Unit.Dot).Matter;
        return Math.Min(Capacity(hexagon), price > 0 ? KnownMatter(hexagon) / price : Capacity(hexagon));
    }

    /// <summary>
    /// The dots the hexagon lacks: the harvesters worth training there and one per construction,
    /// minus the dots it will have.
    /// </summary>
    public int MissingDots(Hexagon hexagon, CommandsBuilder commands)
    {
        return WorthwhileHarvesters(hexagon) + Constructions(hexagon, commands).Sum() - Dots(hexagon, commands);
    }

    /// <summary>
    /// The dots the planes of the hexagon train per turn.
    /// </summary>
    public double DotTrainingRate(Hexagon hexagon)
    {
        return (double)Occupancy.TrainingSlots(Player.Compounds.GetValueOrDefault(hexagon)).Dot / Math.Max(1, (int)Settings.TrainingDuration.Dot);
    }

    /// <summary>
    /// How many turns the hexagon still yields at the income of this turn, or null without income.
    /// </summary>
    public int? TurnsUntilEmpty(Hexagon hexagon)
    {
        int income = Income.GetValueOrDefault(hexagon)?.Matter ?? 0;
        return income > 0 ? (KnownMatter(hexagon) + income - 1) / income : null;
    }

    /// <summary>
    /// How many turns a dot walks from one hexagon to another.
    /// </summary>
    public int WalkTurns(Hexagon origin, Hexagon target)
    {
        int range = Math.Max(1, (int)Movement.Range(Settings).Dot);
        return (origin.DistanceTo(target) + range - 1) / range;
    }

    public bool IsWorthAPlane(Hexagon hexagon)
    {
        return Settings.HexagonSettings.TryGetValue(hexagon, out HexagonSettings? hexagonSettings) &&
            hexagonSettings.IsBuildable &&
            KnownMatter(hexagon) > Costs.Construction(Settings, Building.Plane).Matter;
    }

    /// <summary>
    /// The hexagons a pioneer can claim: worth a plane, no building there and, as far as the player
    /// knows, no unit of anybody else. Own fighting units there guard it; an own dot there waits
    /// for a plane already (<see cref="PlaneSites"/>).
    /// </summary>
    public IEnumerable<Hexagon> FreeFields(CommandsBuilder commands)
    {
        foreach (Hexagon hexagon in Ordered(Settings.HexagonSettings.Keys))
        {
            if (IsWorthAPlane(hexagon) &&
                Buildings(hexagon, commands).IsEmpty &&
                Player.Armies.GetValueOrDefault(hexagon).Dot <= 0 &&
                KnownBuildings(hexagon).IsEmpty &&
                KnownUnits(hexagon) == 0)
            {
                yield return hexagon;
            }
        }
    }

    /// <summary>
    /// The hexagons on which a dot waits for a plane: a free dot stays there, the hexagon is worth
    /// a plane, no plane of the player stands or is built there and no opponent is known to live
    /// there. The pioneer only passing through does not wait.
    /// </summary>
    public IEnumerable<Hexagon> PlaneSites(CommandsBuilder commands, Pioneer? pioneer)
    {
        foreach (Hexagon hexagon in Ordered(Player.Armies.Keys))
        {
            if (pioneer is { } passing && passing.Target != hexagon && passing.Position == hexagon)
            {
                continue;
            }
            if (Buildings(hexagon, commands).Plane <= 0 &&
                Occupancy.FreeDots(Staying(hexagon, commands), Constructions(hexagon, commands)) > (Scout?.Holds(hexagon) == true ? 1 : 0) &&
                IsWorthAPlane(hexagon) &&
                KnownBuildings(hexagon).IsEmpty)
            {
                yield return hexagon;
            }
        }
    }

    /// <summary>
    /// A dictionary has no order; the dice need one, so that a seed always gives the same play.
    /// </summary>
    public static IEnumerable<Hexagon> Ordered(IEnumerable<Hexagon> hexagons)
    {
        return hexagons.OrderBy(x => x.X).ThenBy(x => x.Y);
    }
}
