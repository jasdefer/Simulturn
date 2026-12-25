using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Bots.Catalog.Search;

/// <summary>
/// What the matter is spent on.
/// </summary>
internal sealed partial class Steward
{
    private void Spend()
    {
        int plane = Costs.Construction(_settings, Building.Plane).Matter;
        if (_claim is Hexagon claim)
        {
            if (On(claim).FreeDots > 0)
            {
                if (!Construct(claim, Building.Plane))
                {
                    _reserve = plane;
                }
            }
            else if (_claimDistance > 0)
            {
                _reserve = Math.Max(0, plane - (_income * _claimDistance));
            }
        }
        if (Fields() == 0 && IsMatterLeft())
        {
            // Without a field nothing can ever be paid again: the next plane comes before everything.
            _reserve = plane;
        }
        BuildAxes();
        int trainingBuildings = _allBuildings.Dome + _allBuildings.Cube + _allBuildings.Pyramid;
        Unit best = BestType();
        if (trainingBuildings < _strategy.EarlyTrainingBuildings)
        {
            if (ConstructAnywhere(GameSettings.TrainingBuilding(best)))
            {
                trainingBuildings++;
            }
            else
            {
                _reserve = Math.Max(_reserve, Costs.Construction(_settings, GameSettings.TrainingBuilding(best)).Matter);
            }
        }
        TrainDots();
        if (_strategy.Research)
        {
            Research(best);
        }
        if (Occupancy.TrainingSlots(_allBuildings)[best] <= 0 && _bestIsNeeded)
        {
            ConstructAnywhere(GameSettings.TrainingBuilding(best));
        }
        TrainFighters(best);
        int price = Costs.Construction(_settings, GameSettings.TrainingBuilding(best)).Matter;
        // What the buildings there cannot spend in the next two turns pays for another one.
        double spent = trainingBuildings * MatterPerTrainingBuilding;
        if (_matter - _reserve >= price && _matter - _reserve - price + (2 * _income) > spent + BuildingMargin)
        {
            ConstructAnywhere(GameSettings.TrainingBuilding(best));
        }
    }

    /// <summary>
    /// Whether there is a hexagon left that is worth a plane and has none of an opponent.
    /// </summary>
    private bool IsMatterLeft()
    {
        foreach ((Hexagon hexagon, int matter) in _state.RemainingMatter)
        {
            if (matter < FieldWorth || !_settings.HexagonSettings[hexagon].IsBuildable)
            {
                continue;
            }
            bool taken = false;
            foreach ((Hexagon other, Compound compound) in _enemyBuildings)
            {
                taken |= other == hexagon && compound.Plane > 0;
            }
            if (!taken)
            {
                return true;
            }
        }
        return false;
    }

    private void BuildAxes()
    {
        int axisSpace = _settings.ProvidedSpace.Axis;
        if (axisSpace <= 0)
        {
            return;
        }
        int fighterSlots = _allBuildings.Dome + _allBuildings.Cube + _allBuildings.Pyramid;
        int wantedDots = WantedDots() - _dots - _trainingDots;
        double perTurn = Math.Min((fighterSlots * 1.5) + Math.Min(_allBuildings.Plane, Math.Max(0, wantedDots)), Math.Max(2, (_income + (_matter / 4.0)) / 60.0));
        while (_space + _pendingSpace < perTurn * (_settings.ConstructionDuration.Axis + 1))
        {
            if (!ConstructAnywhere(Building.Axis))
            {
                if (_space < perTurn)
                {
                    _reserve += Costs.Construction(_settings, Building.Axis).Matter;
                }
                return;
            }
            _pendingSpace += axisSpace;
        }
    }

    private int WantedDots()
    {
        int wanted = 0;
        foreach (Field field in _fields.Values)
        {
            wanted += field.Wanted;
        }
        if (Fields() < WantedFields() && _claim is not null)
        {
            wanted += 2;
        }
        if (_post is not null)
        {
            wanted++;
        }
        return Math.Min(wanted, _strategy.DotLimit);
    }

    private void TrainDots()
    {
        int missing = WantedDots() - _dots - _trainingDots;
        foreach (Hexagon hexagon in _me.Compounds.Keys.Order())
        {
            Field field = _fields[hexagon];
            int slots = field.Buildings.Plane - field.Trainings.Dot;
            while (slots > 0 && missing > 0 && Train(hexagon, Unit.Dot))
            {
                slots--;
                missing--;
            }
        }
    }

    private void TrainFighters(Unit best)
    {
        foreach (bool preferred in (bool[])[true, false])
        {
            foreach (Hexagon hexagon in _me.Compounds.Keys.Order())
            {
                Field field = _fields[hexagon];
                foreach (Unit unit in _fighterTypes)
                {
                    if (unit == best != preferred)
                    {
                        continue;
                    }
                    int slots = field.Buildings[GameSettings.TrainingBuilding(unit)] - field.Trainings[unit];
                    while (slots > 0 && (preferred || _matter - _reserve + _income >= 2 * Costs.Training(_settings, unit).Matter) && Train(hexagon, unit))
                    {
                        slots--;
                    }
                }
            }
        }
    }

    private bool Train(Hexagon hexagon, Unit unit)
    {
        OrderCost price = Costs.Training(_settings, unit);
        if (_matter - _reserve < price.Matter || _space < price.Space)
        {
            return false;
        }
        _matter -= price.Matter;
        _space -= price.Space;
        _commands.Train(hexagon, Army.FromUnit(unit, 1));
        return true;
    }

    private bool ConstructAnywhere(Building building)
    {
        Hexagon? best = null;
        double bestScore = double.MinValue;
        foreach ((Hexagon hexagon, Field field) in _fields)
        {
            if (field.FreeDots <= 0 || (field.Buildings.IsEmpty && (building != Building.Axis || _space > 0)))
            {
                continue;
            }
            int enemy = int.MaxValue;
            foreach ((Hexagon other, _) in _enemyBuildings)
            {
                enemy = Math.Min(enemy, other.DistanceTo(hexagon));
            }
            double score = (field.Buildings.IsEmpty ? -20 : 0) + Math.Min(enemy, 100) + (Count(field.Buildings) * 0.5) + (EnemiesWithin(hexagon, 1, false).IsEmpty ? 0 : -50);
            if (score > bestScore || (score == bestScore && hexagon.CompareTo(best!.Value) < 0))
            {
                best = hexagon;
                bestScore = score;
            }
        }
        return best is Hexagon site && Construct(site, building);
    }

    private bool Construct(Hexagon hexagon, Building building)
    {
        int price = Costs.Construction(_settings, building).Matter;
        Field field = On(hexagon);
        if (field.FreeDots <= 0 || _matter - (building == Building.Plane ? 0 : _reserve) < price || !_settings.HexagonSettings[hexagon].IsBuildable)
        {
            return false;
        }
        _matter -= price;
        field.FreeDots--;
        _commands.Construct(hexagon, Compound.FromBuilding(building, 1));
        _allBuildings += Compound.FromBuilding(building, 1);
        return true;
    }

    /// <summary>
    /// Researches the exponent of the most common own type once it adds more strength than the units the matter buys.
    /// </summary>
    private void Research(Unit best)
    {
        Army all = _ownFighters + _trainingFighters;
        Unit most = best;
        foreach (Unit unit in _fighterTypes)
        {
            if (all[unit] > all[most])
            {
                most = unit;
            }
        }
        Upgrade upgrade = most switch
        {
            Unit.Triangle => Upgrade.TriangleExponent,
            Unit.Circle => Upgrade.CircleExponent,
            _ => Upgrade.SquareExponent
        };
        byte level = _me.UpgradeLevels.GetValueOrDefault(upgrade);
        if (_settings.NextUpgradeLevel(upgrade, level) is not { } next || _matter - _reserve < next.Cost)
        {
            return;
        }
        int count = all[most];
        double units = (double)next.Cost / Costs.Training(_settings, most).Matter;
        double exponent = Combat.GetExponent(_settings, _me.UpgradeLevels)[most] / 100.0;
        double raised = Combat.GetExponent(_settings, _me.UpgradeLevels.SetItem(upgrade, (byte)(level + 1)))[most] / 100.0;
        if (Math.Pow(count, raised) <= Math.Pow(count + (units * ResearchMargin), exponent))
        {
            return;
        }
        foreach (Research pending in _me.Researches.Values)
        {
            if (pending.Upgrade == upgrade)
            {
                return;
            }
        }
        foreach ((Hexagon hexagon, Field field) in _fields)
        {
            if (field.FreeDots > 0 && !_me.Researches.ContainsKey(hexagon) && _settings.HexagonSettings[hexagon].ResearchableUpgrades.Contains(upgrade))
            {
                _commands.Research(hexagon, upgrade);
                field.FreeDots--;
                _matter -= next.Cost;
                return;
            }
        }
    }

    /// <summary>
    /// A ratio of strengths as a value from -1 to 1.
    /// </summary>
    private static double Balance(double ratio)
    {
        return double.IsInfinity(ratio) ? 1 : (ratio - 1) / (ratio + 1);
    }

    /// <summary>
    /// The type the player has fewest of among the ones it can train, any type without a training building.
    /// </summary>
    private Unit Scarcest(Army own)
    {
        Army slots = Occupancy.TrainingSlots(_allBuildings);
        Unit best = _fighterTypes[0];
        double least = double.MaxValue;
        foreach (Unit unit in _fighterTypes)
        {
            double share = slots[unit] <= 0 ? 1e6 : (double)own[unit] / slots[unit];
            if (share < least)
            {
                best = unit;
                least = share;
            }
        }
        return best;
    }

    /// <summary>
    /// The fighting type that helps the own army most against the army of the opponents.
    /// </summary>
    private Unit BestType()
    {
        Army own = _ownFighters + _trainingFighters;
        Army enemy = _enemyFighters;
        foreach ((string id, PlayerState player) in _state.PlayerStates)
        {
            if (id == _playerId)
            {
                continue;
            }
            foreach (Army training in player.Trainings.Values)
            {
                enemy += training with { Dot = 0 };
            }
            // What the training buildings of the opponent give next.
            foreach (Compound compound in player.Compounds.Values)
            {
                enemy += Occupancy.TrainingSlots(compound) with { Dot = 0 };
            }
        }
        if (_strategy.Spread)
        {
            return Scarcest(own);
        }
        Unit best = _fighterTypes[0];
        double bestValue = double.MinValue;
        double bestTrainable = double.MinValue;
        Army slots = Occupancy.TrainingSlots(_allBuildings);
        int round = Math.Max(1, _allBuildings.Dome + _allBuildings.Cube + _allBuildings.Pyramid);
        foreach (Unit unit in _fighterTypes)
        {
            Army grown = own.AddUnit(unit, (short)round);
            double value = 0;
            if (!enemy.IsEmpty)
            {
                // The same size, so that the types decide and not the numbers.
                double scale = (double)grown.Total / enemy.Total;
                Army same = enemy.ScaleAndRound(scale);
                // As many units of every fighting type, together about as many as the own army.
                short third = (short)((grown.Total + 2) / 3);
                Army even = new() { Triangle = third, Circle = third, Square = third };
                value = Balance(ExactRatio(grown, same)) + (CounterWeight * Balance(ExactRatio(grown, Leaning(same, grown)))) + (EvenWeight * Balance(ExactRatio(grown, even)));
            }
            value += 0.05 * Math.Min(own[unit], (short)10) / 10.0;
            if (slots[unit] > 0)
            {
                bestTrainable = Math.Max(bestTrainable, value);
            }
            if (value > bestValue)
            {
                best = unit;
                bestValue = value;
            }
        }
        _bestIsNeeded = bestValue > bestTrainable + 0.05;
        return best;
    }

    private bool _bestIsNeeded;
}
