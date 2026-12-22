using Simulturn.Core.Assessment;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Extensions;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Bots.Catalog.Rules;

/// <summary>
/// Units of one opponent as far as the player can tell: the dots that harvest on a hexagon of the
/// opponent with a plane, and the rest, taken for fighting units.
/// </summary>
internal readonly record struct SightedUnits(int Fighters, int Dots)
{
    public int Total => Fighters + Dots;

    public static SightedUnits operator +(SightedUnits left, SightedUnits right)
    {
        return new SightedUnits(left.Fighters + right.Fighters, left.Dots + right.Dots);
    }
}

/// <summary>
/// What the <see cref="RuleBot"/> assumes about the opponents beyond what it knows
/// (<see cref="Knowledge"/>): which units can stand on a hexagon at the end of the turn, which of
/// them are dots, what is left of a neutral guard and which mix an army of an opponent has. Every
/// opponent is kept apart under its player id. It is made for one view, which never changes, so
/// what the forecasts of a turn ask again and again is worked out once and kept.
/// </summary>
internal sealed class OpponentModel
{
    private readonly Knowledge _knowledge;
    private readonly PlayerGameState _view;
    private readonly Dictionary<Hexagon, ImmutableDictionary<string, SightedUnits>> _reaching = [];
    private readonly Dictionary<(string Opponent, SightedUnits Units), UncertainArmy> _armies = [];

    public OpponentModel(PlayerGameState view, Knowledge knowledge)
    {
        _view = view;
        _knowledge = knowledge;
        Opponents = [.. view.PlayerIds
            .Where(x => x != view.PlayerId && !view.Standing.DefeatedPlayerIds.Contains(x))
            .Order(StringComparer.Ordinal)];
    }

    /// <summary>
    /// The opponents still in the game.
    /// </summary>
    public ImmutableArray<string> Opponents { get; }

    private GameSettings Settings => _view.GameSettings;

    /// <summary>
    /// The neutral army on the hexagon. It never moves and has no upgrades, so the settings tell
    /// its types; once units of it have fallen, the ones left are taken in the same proportions.
    /// </summary>
    public Army NeutralArmy(Hexagon hexagon)
    {
        Army start = Settings.HexagonSettings[hexagon].NeutralArmy;
        Known<ImmutableDictionary<string, int>> units = _knowledge.Units(hexagon);
        return units.SeenIn is null ? start : FightForecast.Slice(start, units.Value.GetValueOrDefault(Neutral.Id));
    }

    /// <summary>
    /// The units of every opponent that can stand on the hexagon at the end of the turn: an
    /// opponent can always move. Everything seen this turn that a unit of any type could bring
    /// there counts. Out of sight, what was last seen on the hexagon may still stand there, and a
    /// hexagon never seen holds the start army of an opponent; the units seen now may be the
    /// same ones, so per opponent the larger of the two counts, not their sum.
    /// </summary>
    public ImmutableDictionary<string, SightedUnits> Reaching(Hexagon hexagon)
    {
        if (!_reaching.TryGetValue(hexagon, out ImmutableDictionary<string, SightedUnits>? reaching))
        {
            reaching = FindReaching(hexagon);
            _reaching.Add(hexagon, reaching);
        }
        return reaching;
    }

    private ImmutableDictionary<string, SightedUnits> FindReaching(Hexagon hexagon)
    {
        Dictionary<string, SightedUnits> reaching = [];
        foreach ((Hexagon seen, HexagonObservation observation) in _view.Observations.Where(x => Movement.MayReach(Settings, x.Key.DistanceTo(hexagon))))
        {
            foreach ((string opponent, int units) in observation.OpponentUnitCounts.Where(x => x.Key != Neutral.Id))
            {
                reaching[opponent] = reaching.GetValueOrDefault(opponent) + Harvesting(seen, opponent, units);
            }
        }
        if (_view.Observations.GetValueOrDefault(hexagon)?.Visibility >= FogOfWar.UnitObservationThreshold)
        {
            return reaching.ToImmutableDictionary();
        }
        foreach ((string opponent, SightedUnits remembered) in Remembered(hexagon))
        {
            if (remembered.Total > reaching.GetValueOrDefault(opponent).Total)
            {
                reaching[opponent] = remembered;
            }
        }
        return reaching.ToImmutableDictionary();
    }

    /// <summary>
    /// The units of every opponent on the hexagon as last seen; never seen, the start army of an
    /// opponent who starts there, whose types the settings tell.
    /// </summary>
    private IEnumerable<(string Opponent, SightedUnits Units)> Remembered(Hexagon hexagon)
    {
        Known<ImmutableDictionary<string, int>> units = _knowledge.Units(hexagon);
        if (units.SeenIn is not null)
        {
            return units.Value
                .Where(x => x.Key != Neutral.Id)
                .Select(x => (x.Key, Harvesting(hexagon, x.Key, x.Value)));
        }
        if (Settings.HexagonSettings[hexagon].PlayerInitialization is { } start && start.StartingPlayerId != _view.PlayerId)
        {
            return [(start.StartingPlayerId, new SightedUnits(start.InitialArmy.Total - start.InitialArmy.Dot, start.InitialArmy.Dot))];
        }
        return [];
    }

    /// <summary>
    /// Units of an opponent on a hexagon: where it has a plane and matter is left, as many of them
    /// as harvest there are taken for dots, the rest for fighting units.
    /// </summary>
    private SightedUnits Harvesting(Hexagon hexagon, string opponent, int units)
    {
        bool harvests = _knowledge.Buildings(hexagon).Value.GetValueOrDefault(opponent).Plane > 0 && _knowledge.Matter(hexagon).Value > 0;
        int dots = harvests ? Math.Min(units, Harvest.Capacity(Settings, hexagon).Dot) : 0;
        return new SightedUnits(units - dots, dots);
    }

    /// <summary>
    /// The fighting units the known training buildings of the opponent train at once.
    /// </summary>
    public Army TrainingSlots(string opponent)
    {
        Compound buildings = Settings.HexagonSettings.Keys
            .Order()
            .Select(x => _knowledge.Buildings(x).Value.GetValueOrDefault(opponent))
            .Sum();
        return Occupancy.TrainingSlots(buildings) with { Dot = 0 };
    }

    /// <summary>
    /// The mix an army of the opponent with this many fighting units is expected to have, from
    /// what it kept in its last fight with the player and the training buildings the player knows.
    /// </summary>
    public ExpectedMix Mix(string opponent, int units)
    {
        return Compositions.Expected(_knowledge.LastSurvivors.GetValueOrDefault(opponent), units, TrainingSlots(opponent));
    }

    /// <summary>
    /// The army of the opponent with this many fighting units and dots, in every composition the
    /// bot assumes, weighted by its expected mix, with the upgrades known of the opponent.
    /// </summary>
    public UncertainArmy ArmyOf(string opponent, SightedUnits units)
    {
        if (!_armies.TryGetValue((opponent, units), out UncertainArmy? army))
        {
            army = AssumeArmy(opponent, units);
            _armies.Add((opponent, units), army);
        }
        return army;
    }

    private UncertainArmy AssumeArmy(string opponent, SightedUnits units)
    {
        Army dots = Army.FromUnit(Unit.Dot, (short)units.Dots);
        ImmutableArray<ArmyVariant> variants = Compositions.Weighted(units.Fighters, Mix(opponent, units.Fighters));
        return new UncertainArmy(_knowledge.UpgradesOf(opponent), [.. variants.Select(x => x with { Army = x.Army + dots })]);
    }
}
