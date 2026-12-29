using System.Runtime.CompilerServices;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Bots.Catalog.Search;

/// <summary>
/// Plays one turn of one player by a <see cref="Strategy"/>, on a full game state. It is made to
/// be asked thousands of times per turn of the real game, so it holds nothing between turns. What
/// the player is after and how careful it is are numbers of the strategy. Fixed here are only the
/// weights by which it picks a hexagon to flee to, to build or to settle on and a way past others;
/// a price, a duration or a fight comes from the engine.
/// </summary>
internal sealed partial class Steward
{
    private static readonly Unit[] _fighterTypes = [.. Combat.CounteringUnits];

    /// <summary>
    /// The hexagons of a map a plane could ever pay on. They are the same all game, and every turn asks for them.
    /// </summary>
    private static readonly ConditionalWeakTable<GameSettings, Hexagon[]> _richHexagons = [];

    private readonly GameState _state;
    private readonly GameSettings _settings;
    private readonly PlayerState _me;
    private readonly string _playerId;
    private readonly Strategy _strategy;
    private readonly Intent _intent;
    private readonly CommandsBuilder _commands = new();

    private readonly Dictionary<Hexagon, Field> _fields = [];

    /// <summary>
    /// The hexagons with own buildings.
    /// </summary>
    private readonly List<Hexagon> _bases = [];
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

    /// <summary>
    /// Which of two hexagons comes first where nothing else tells them apart.
    /// </summary>
    private readonly Comparison<Hexagon> _order;

    private Steward(GameState state, string playerId, Intent intent, Hexagon? post)
    {
        _state = state;
        _settings = state.GameSettings;
        _playerId = playerId;
        _me = state.PlayerStates[playerId];
        _intent = intent;
        _strategy = intent.Strategy;
        _post = post;
        _order = _strategy.ForwardFirst ? SeatOrder.Of(_settings, playerId) : SeatOrder.Plain;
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

    /// <summary>
    /// The orders of a player that plays by the strategy alone.
    /// </summary>
    public static IReadOnlyDictionary<Hexagon, Command> Orders(GameState state, string playerId, Strategy strategy)
    {
        return Orders(state, playerId, new Intent(strategy));
    }

    /// <param name="post">Where a spare dot goes to watch the opponents, if anywhere.</param>
    public static IReadOnlyDictionary<Hexagon, Command> Orders(GameState state, string playerId, Intent intent, Hexagon? post = null)
    {
        Steward steward = new(state, playerId, intent, post);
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

    /// <summary>
    /// The type of fighting unit a player trains next that plays by the strategy.
    /// </summary>
    public static Unit TypeToTrain(GameState state, string playerId, Strategy strategy)
    {
        Steward steward = new(state, playerId, new Intent(strategy), post: null);
        steward.Survey();
        return steward.Best;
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
    /// the program, so everything is read in a fixed order of the hexagons, and all loops over the
    /// fields and the opponents that follow keep it: otherwise a game could not be played again.
    /// </summary>
    private void Survey()
    {
        _matter = _me.Matter;
        _space = _me.AvailableSpace - _me.UsedSpace;
        foreach ((Hexagon hexagon, Army army) in SortedEntries.ByHexagon(_me.Armies, _order))
        {
            Field field = On(hexagon);
            field.Army = army;
            field.FreeDots = army.Dot;
            _ownFighters += army with { Dot = 0 };
            _dots += army.Dot;
        }
        foreach ((Hexagon hexagon, Compound compound) in SortedEntries.ByHexagon(_me.Compounds, _order))
        {
            On(hexagon).Buildings = compound;
            _bases.Add(hexagon);
            _allBuildings += compound;
        }
        foreach ((TurnHexagon key, Compound compound) in SortedEntries.ByTurn(_me.Constructions, _order))
        {
            Field field = On(key.Hexagon);
            field.Constructions += compound;
            field.FreeDots -= Count(compound);
            _allBuildings += compound;
            _pendingSpace += compound * _settings.ProvidedSpace;
        }
        foreach ((TurnHexagon key, Army army) in SortedEntries.ByTurn(_me.Trainings, _order))
        {
            On(key.Hexagon).Trainings += army;
            _trainingDots += army.Dot;
            _trainingFighters += army with { Dot = 0 };
        }
        foreach ((Hexagon hexagon, _) in SortedEntries.ByHexagon(_me.Researches, _order))
        {
            On(hexagon).FreeDots--;
        }
        foreach (string id in _state.PlayerIds)
        {
            if (id == _playerId)
            {
                continue;
            }
            PlayerState player = _state.PlayerStates[id];
            foreach ((Hexagon hexagon, Army army) in SortedEntries.ByHexagon(player.Armies, _order))
            {
                _enemies.Add((id, hexagon, army));
                _enemyFighters += army with { Dot = 0 };
            }
            foreach ((Hexagon hexagon, Compound compound) in SortedEntries.ByHexagon(player.Compounds, _order))
            {
                _enemyBuildings.Add((hexagon, compound));
            }
        }
        foreach ((Hexagon hexagon, Field field) in _fields)
        {
            int capacity = Harvest.Capacity(_settings, hexagon).Dot;
            if (field.HasPlane)
            {
                field.Wanted = Math.Min(capacity, (int)(field.Matter / _strategy.MatterPerDot));
            }
            if (field.Buildings.Plane > 0)
            {
                _income += Math.Min(_settings.Income.Dot * Math.Min(capacity, (int)field.Army.Dot), field.Matter);
            }
        }
    }

    private static Hexagon[] RichHexagons(GameSettings settings)
    {
        return _richHexagons.GetValue(settings, x => [.. x.Hexagons.Where(y => x.HexagonSettings[y].Matter > 0 && x.HexagonSettings[y].IsBuildable)]);
    }

    private static int Count(Compound compound) => compound.Axis + compound.Cube + compound.Dome + compound.Plane + compound.Pyramid;
}
