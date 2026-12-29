using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Rules.Model.Upgrades;

namespace Simulturn.Bots.Catalog.Search;

/// <summary>
/// What the matter is spent on.
/// </summary>
internal sealed partial class Steward
{
    private void Spend()
    {
        int plane = Costs.Construction(_settings, Building.Plane).Matter;
        if (_strategy.SecuresDots && _dots + _trainingDots == 0)
        {
            TrainDots(1);
        }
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
        if (trainingBuildings < _strategy.EarlyTrainingBuildings)
        {
            Building building = GameSettings.TrainingBuilding(Best);
            if (ConstructAnywhere(building))
            {
                trainingBuildings++;
            }
            else
            {
                _reserve = Math.Max(_reserve, Costs.Construction(_settings, building).Matter);
            }
        }
        TrainDots(WantedDots() - _dots - _trainingDots);
        if (_matter - _reserve >= CheapestForTheArmy())
        {
            SpendOnTheArmy(trainingBuildings);
        }
    }

    private void SpendOnTheArmy(int trainingBuildings)
    {
        Unit best = Best;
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
        double spent = trainingBuildings * _strategy.MatterPerTrainingBuilding;
        if (_matter - _reserve >= price && _matter - _reserve - price + (_strategy.IncomeAhead * _income) > spent + _strategy.BuildingMargin)
        {
            ConstructAnywhere(GameSettings.TrainingBuilding(best));
        }
    }

    /// <summary>
    /// Below this matter nothing for the army can be ordered. In most turns a bot plays ahead that is
    /// so, and nobody has to work out what would be best.
    /// </summary>
    private int CheapestForTheArmy()
    {
        int cheapest = int.MaxValue;
        foreach (Unit unit in _fighterTypes)
        {
            cheapest = Math.Min(cheapest, Costs.Training(_settings, unit).Matter);
            cheapest = Math.Min(cheapest, Costs.Construction(_settings, GameSettings.TrainingBuilding(unit)).Matter);
            cheapest = Math.Min(cheapest, NextLevel(ExponentOf(unit))?.Cost ?? int.MaxValue);
        }
        return cheapest;
    }

    /// <summary>
    /// Whether there is a hexagon left that is worth a plane and has none of an opponent.
    /// </summary>
    private bool IsMatterLeft()
    {
        foreach (Hexagon hexagon in RichHexagons(_settings))
        {
            if (_state.RemainingMatter[hexagon] < _strategy.FieldWorth)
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
        double perTurn = Math.Min((fighterSlots * _strategy.SpacePerTrainingBuilding) + Math.Min(_allBuildings.Plane, Math.Max(0, wantedDots)), Math.Max(2, (_income + (_matter / 4.0)) / _strategy.MatterPerSpace));
        while (_space + _pendingSpace < perTurn * (_settings.ConstructionDuration.Axis + _strategy.TurnsAheadForAxes))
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
            wanted += _strategy.DotsForTheNextField;
        }
        if (_post is not null)
        {
            wanted++;
        }
        return Math.Min(wanted, _strategy.DotLimit);
    }

    private void TrainDots(int missing)
    {
        foreach (Hexagon hexagon in _bases)
        {
            Field field = _fields[hexagon];
            if (_strategy.SecuresDots && IsDeadly(hexagon, field))
            {
                continue;
            }
            int slots = field.Buildings.Plane - field.Trainings.Dot;
            while (slots > 0 && missing > 0 && Train(hexagon, Unit.Dot))
            {
                field.Trainings += Army.FromUnit(Unit.Dot, 1);
                _trainingDots++;
                slots--;
                missing--;
            }
        }
    }

    /// <summary>
    /// Whether an army of an opponent stands on the hexagon that kills every dot trained there.
    /// </summary>
    private bool IsDeadly(Hexagon hexagon, Field field)
    {
        Army attackers = EnemiesWithin(hexagon, 0, true);
        return attackers.Total > attackers.Dot && Ratio(Arriving(hexagon) + new Army() { Dot = field.Army.Dot }, attackers) <= 1;
    }

    private void TrainFighters(Unit best)
    {
        foreach (bool preferred in (bool[])[true, false])
        {
            foreach (Hexagon hexagon in _bases)
            {
                Field field = _fields[hexagon];
                foreach (Unit unit in _fighterTypes)
                {
                    if (unit == best != preferred)
                    {
                        continue;
                    }
                    int slots = field.Buildings[GameSettings.TrainingBuilding(unit)] - field.Trainings[unit];
                    while (slots > 0 && (preferred || _matter - _reserve + _income >= _strategy.UnitsForOtherTypes * Costs.Training(_settings, unit).Matter) && Train(hexagon, unit))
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
        Upgrade upgrade = ExponentOf(most);
        int count = all[most];
        // One unit is as strong with any exponent.
        if (count <= 1 || NextLevel(upgrade) is not { } next || _matter - _reserve < next.Cost || ResearchSite(upgrade) is not Hexagon site)
        {
            return;
        }
        double units = (double)next.Cost / Costs.Training(_settings, most).Matter;
        double exponent = Combat.GetExponent(_settings, _me.UpgradeLevels)[most] / 100.0;
        double raised = Combat.GetExponent(_settings, _me.UpgradeLevels.SetItem(upgrade, (byte)(_me.UpgradeLevels.GetValueOrDefault(upgrade) + 1)))[most] / 100.0;
        if (Math.Pow(count, raised) <= Math.Pow(count + (units * _strategy.ResearchMargin), exponent))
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
        _commands.Research(site, upgrade);
        _fields[site].FreeDots--;
        _matter -= next.Cost;
    }

    private Hexagon? ResearchSite(Upgrade upgrade)
    {
        foreach ((Hexagon hexagon, Field field) in _fields)
        {
            if (field.FreeDots > 0 && !_me.Researches.ContainsKey(hexagon) && _settings.HexagonSettings[hexagon].ResearchableUpgrades.Contains(upgrade))
            {
                return hexagon;
            }
        }
        return null;
    }

    private UpgradeLevel? NextLevel(Upgrade upgrade) => _settings.NextUpgradeLevel(upgrade, _me.UpgradeLevels.GetValueOrDefault(upgrade));

    private static Upgrade ExponentOf(Unit unit) => unit switch
    {
        Unit.Triangle => Upgrade.TriangleExponent,
        Unit.Circle => Upgrade.CircleExponent,
        _ => Upgrade.SquareExponent
    };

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
        if (_intent.Training is { } wanted)
        {
            _bestIsNeeded = true;
            return wanted.Unit;
        }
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
                int types = _fighterTypes.Length;
                Army even = (grown.Total + types - 1) / types * FightingUnits.OneOfEach;
                value = Balance(ExactRatio(grown, same));
                if (_strategy.CounterWeight > 0)
                {
                    value += _strategy.CounterWeight * Balance(ExactRatio(grown, Leaning(same, grown)));
                }
                if (_strategy.EvenWeight > 0)
                {
                    value += _strategy.EvenWeight * Balance(ExactRatio(grown, even));
                }
            }
            value += _strategy.OwnTypeBonus * Math.Min(own[unit], (short)10) / 10.0;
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
        _bestIsNeeded = bestValue > bestTrainable + _strategy.NewTypeMargin;
        return best;
    }

    private bool _bestIsNeeded;

    private Unit? _best;

    /// <inheritdoc cref="BestType"/>
    private Unit Best => _best ??= BestType();
}
