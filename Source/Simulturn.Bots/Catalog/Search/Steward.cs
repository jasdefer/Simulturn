using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Bots.Catalog.Search;

/// <summary>
/// Plays one turn of one player by a <see cref="Strategy"/>, on a full game state. It is made to
/// be asked thousands of times per turn of the real game, so it holds nothing between turns. The
/// values were found in the arena; everything that is a price, a duration or a fight comes from the engine.
/// </summary>
internal sealed partial class Steward
{
    /// <summary>
    /// Below this matter a hexagon is no longer a field: it runs out before the next one is ready.
    /// </summary>
    private const int FieldWorth = 1500;

    /// <summary>
    /// The dots and the fighting units from which on the player wants one field more than its strategy says.
    /// </summary>
    private const int DotsForAnotherField = 20;
    private const int FightersForAnotherField = 4;

    /// <summary>
    /// The matter two turns ahead a training building uses up with its units and their space, and
    /// what must be left beyond that before another one is ordered.
    /// </summary>
    private const int MatterPerTrainingBuilding = 245;
    private const int BuildingMargin = 300;

    /// <summary>
    /// How much more a research must bring than the units its matter would buy: it comes later.
    /// </summary>
    private const int ResearchMargin = 2;

    /// <summary>
    /// What an army is worth against the counter of its most common type and against equal parts,
    /// beside the army the opponents are believed to have. The first keeps the own army mixed: with
    /// less of it the player trains a single type for the whole game, with more it no longer answers
    /// what it knows.
    /// </summary>
    private const double CounterWeight = 0.4;
    private const double EvenWeight = 0.5;

    /// <summary>
    /// The attack ratio of a player that will never earn anything again.
    /// </summary>
    private const double RuinRatio = 0.7;

    /// <summary>
    /// What a dot is worth as a target beside a fighting unit. Dots are often only imagined: if they
    /// were worth as much, an army would chase them past a building it could raze.
    /// </summary>
    private const double DotValue = 0.5;

    /// <summary>
    /// The strength against the whole force of the opponents an army needs to leave its only base.
    /// </summary>
    private const double PassingRatio = 0.9;

    /// <summary>
    /// The strength and the size of an army that settles a hexagon next to an opponent.
    /// </summary>
    private const double EscortRatio = 1.2;
    private const int EscortSize = 4;

    /// <summary>
    /// The strength of dots that go back to the field they were driven from.
    /// </summary>
    private const double RetakeRatio = 1.1;

    /// <summary>
    /// The part of an army a neutral army may cost.
    /// </summary>
    private const double GuardLoss = 0.15;

    /// <summary>
    /// How far a group goes to defend own buildings instead of joining the main army.
    /// </summary>
    private const int DefenseRange = 3;

    private static readonly Unit[] _fighterTypes = [.. Combat.CounteringUnits];

    private readonly GameState _state;
    private readonly GameSettings _settings;
    private readonly PlayerState _me;
    private readonly string _playerId;
    private readonly Strategy _strategy;
    private readonly CommandsBuilder _commands = new();

    private readonly Dictionary<Hexagon, Field> _fields = [];
    private readonly List<(string Player, Hexagon Hexagon, Army Army)> _enemies = [];
    private readonly List<(Hexagon Hexagon, Compound Compound)> _enemyBuildings = [];
    private Army _enemyFighters;
    private Army _ownFighters;
    private Army _trainingFighters;
    private int _matter;
    private int _space;
    private int _pendingSpace;
    private int _dots;
    private int _trainingDots;
    private int _income;
    private int _reserve;
    private Compound _allBuildings;

    private readonly Hexagon? _post;

    private readonly Hexagon? _march;

    private Steward(GameState state, string playerId, Strategy strategy, Hexagon? post, Hexagon? march)
    {
        _post = post;
        _march = march;
        _state = state;
        _settings = state.GameSettings;
        _playerId = playerId;
        _me = state.PlayerStates[playerId];
        _strategy = strategy;
    }

    /// <summary>
    /// A hexagon on which the player holds something, with what is still free there.
    /// </summary>
    private sealed class Field
    {
        public Army Army;
        public Compound Buildings;
        public Compound Constructions;
        public Army Trainings;
        public int FreeDots;
        public int Matter;
        public int Wanted;
        public bool IsThreatened;
        public bool HasPlane => Buildings.Plane > 0 || Constructions.Plane > 0;
    }

    /// <param name="post">Where a spare dot goes to watch the opponents, if anywhere.</param>
    public static IReadOnlyDictionary<Hexagon, Command> Orders(GameState state, string playerId, Strategy strategy, Hexagon? post = null, Hexagon? march = null)
    {
        Steward steward = new(state, playerId, strategy, post, march);
        if (Standing.IsDefeated(steward._me))
        {
            return steward._commands.Commands;
        }
        steward.Survey();
        steward.MoveArmies();
        steward.Flee();
        steward.Retake();
        steward.MoveScout();
        steward.MoveDots();
        steward.Spend();
        return steward._commands.Commands;
    }

    private Field On(Hexagon hexagon)
    {
        if (!_fields.TryGetValue(hexagon, out Field? field))
        {
            field = new Field() { Matter = _state.RemainingMatter.GetValueOrDefault(hexagon) };
            _fields.Add(hexagon, field);
        }
        return field;
    }

    /// <summary>
    /// Reads the state into the fields of this class. A dictionary has another order in every run of
    /// the program, so everything is read in the order of the hexagons, and all loops over the fields
    /// and the opponents that follow keep it: otherwise a game could not be played again.
    /// </summary>
    private void Survey()
    {
        _matter = _me.Matter;
        _space = _me.AvailableSpace - _me.UsedSpace;
        foreach ((Hexagon hexagon, Army army) in _me.Armies.OrderBy(x => x.Key))
        {
            Field field = On(hexagon);
            field.Army = army;
            field.FreeDots = army.Dot;
            _ownFighters += army with { Dot = 0 };
            _dots += army.Dot;
        }
        foreach ((Hexagon hexagon, Compound compound) in _me.Compounds.OrderBy(x => x.Key))
        {
            On(hexagon).Buildings = compound;
            _allBuildings += compound;
        }
        foreach ((TurnHexagon key, Compound compound) in _me.Constructions.OrderBy(x => x.Key.Turn).ThenBy(x => x.Key.Hexagon))
        {
            Field field = On(key.Hexagon);
            field.Constructions += compound;
            field.FreeDots -= Count(compound);
            _allBuildings += compound;
            _pendingSpace += compound * _settings.ProvidedSpace;
        }
        foreach ((TurnHexagon key, Army army) in _me.Trainings.OrderBy(x => x.Key.Turn).ThenBy(x => x.Key.Hexagon))
        {
            On(key.Hexagon).Trainings += army;
            _trainingDots += army.Dot;
            _trainingFighters += army with { Dot = 0 };
        }
        foreach (Hexagon hexagon in _me.Researches.Keys.Order())
        {
            On(hexagon).FreeDots--;
        }
        foreach ((string id, PlayerState player) in _state.PlayerStates.OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            if (id == _playerId)
            {
                continue;
            }
            foreach ((Hexagon hexagon, Army army) in player.Armies.OrderBy(x => x.Key))
            {
                _enemies.Add((id, hexagon, army));
                _enemyFighters += army with { Dot = 0 };
            }
            foreach ((Hexagon hexagon, Compound compound) in player.Compounds.OrderBy(x => x.Key))
            {
                _enemyBuildings.Add((hexagon, compound));
            }
        }
        foreach ((Hexagon hexagon, Field field) in _fields)
        {
            int capacity = Harvest.Capacity(_settings, hexagon).Dot;
            if (field.HasPlane)
            {
                field.Wanted = Math.Min(capacity, field.Matter / 100);
            }
            if (field.Buildings.Plane > 0)
            {
                _income += Math.Min(_settings.Income.Dot * Math.Min(capacity, (int)field.Army.Dot), field.Matter);
            }
        }
    }

    private static int Count(Compound compound) => compound.Axis + compound.Cube + compound.Dome + compound.Plane + compound.Pyramid;

}
