using Simulturn.Core.Rules.Extensions;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Core.Rules.Engine;

/// <summary>
/// What a player can order. A client builds a turn step by step: it asks <see cref="Possible"/>
/// what the commands entered so far leave, takes one order, adds it to its <see cref="CommandsBuilder"/>
/// and asks again. It computes no rule itself and never tries a command the validation refuses.
/// The limits come from the rules
/// <see cref="CommandValidator"/> checks: <see cref="Occupancy"/>, <see cref="Costs"/> and the
/// research rules of the validator itself.
/// </summary>
public static class Orders
{
    private static readonly Command _noCommand = new();

    /// <summary>
    /// What the player of the view can still order after the commands entered so far. The commands
    /// must be valid; every order taken from the result keeps them valid. A defeated player can
    /// order nothing, and once the game is over nobody can.
    /// </summary>
    public static PossibleOrders Possible(PlayerGameState view, IReadOnlyDictionary<Hexagon, Command> commands)
    {
        GameSettings settings = view.GameSettings;
        PlayerState player = view.PlayerState;
        OrderCost budget = Costs.Budget(settings, player, commands);
        var hexagons = ImmutableDictionary.CreateBuilder<Hexagon, PossibleHexagonOrders>();
        if (!view.Standing.TakesOrders(view.PlayerId))
        {
            return new PossibleOrders(budget, hexagons.ToImmutable());
        }

        Dictionary<Hexagon, int> arrivingDots = Occupancy.ArrivingDots(commands);
        foreach (Hexagon hexagon in player.Armies.Keys.Union(player.Compounds.Keys))
        {
            Command command = commands.GetValueOrDefault(hexagon) ?? _noCommand;
            HexagonOccupancy occupancy = Occupancy.On(player, commands, hexagon, arrivingDots);

            PossibleHexagonOrders possible = new(
                PossibleTraining(settings, occupancy, budget),
                PossibleConstruction(settings, hexagon, occupancy, budget),
                PossibleResearch(view, commands, hexagon, command, occupancy.Army),
                Movable(occupancy));
            if (!possible.IsEmpty)
            {
                hexagons.Add(hexagon, possible);
            }
        }
        return new PossibleOrders(budget, hexagons.ToImmutable());
    }

    /// <summary>
    /// A unit needs a free building of its type, its matter and its space.
    /// </summary>
    private static Army PossibleTraining(GameSettings settings, HexagonOccupancy occupancy, OrderCost budget)
    {
        Army freeSlots = Occupancy.FreeTrainingSlots(occupancy);
        return Army.PerUnit(unit =>
            Math.Clamp(Affordable(budget, Costs.Training(settings, unit), takesSpace: true), 0, Math.Max(0, (int)freeSlots[unit])));
    }

    /// <summary>
    /// A building needs a buildable hexagon, a free dot that stays and its matter.
    /// </summary>
    private static Compound PossibleConstruction(GameSettings settings, Hexagon hexagon, HexagonOccupancy occupancy, OrderCost budget)
    {
        if (!settings.HexagonSettings.TryGetValue(hexagon, out HexagonSettings? hexagonSettings) || !hexagonSettings.IsBuildable)
        {
            return Compound.Empty;
        }
        int freeDots = Math.Max(0, Occupancy.FreeDots(occupancy));
        return Compound.PerBuilding(building =>
            Math.Clamp(Affordable(budget, Costs.Construction(settings, building), takesSpace: false), 0, freeDots));
    }

    /// <summary>
    /// The research rules are a yes or no with many conditions, so every upgrade the hexagon
    /// offers is put to the validator. A hexagon takes one research per turn.
    /// </summary>
    private static ImmutableArray<Upgrade> PossibleResearch(PlayerGameState view, IReadOnlyDictionary<Hexagon, Command> commands, Hexagon hexagon, Command command, Army army)
    {
        if (command.Research is not null ||
            !Occupancy.HoldsResearch(army) ||
            !view.GameSettings.HexagonSettings.TryGetValue(hexagon, out HexagonSettings? hexagonSettings))
        {
            return [];
        }
        var possible = ImmutableArray.CreateBuilder<Upgrade>();
        foreach (Upgrade upgrade in hexagonSettings.ResearchableUpgrades.Order())
        {
            if (CommandValidator.AcceptsResearch(view, new CommandsBuilder(commands).Research(hexagon, upgrade).Commands, hexagon))
            {
                possible.Add(upgrade);
            }
        }
        return possible.ToImmutable();
    }

    /// <summary>
    /// Every unit not yet moving can leave; of the dots as many as <see cref="Occupancy.MovableDots"/> lets go.
    /// </summary>
    private static Army Movable(HexagonOccupancy occupancy)
    {
        int movableDots = Occupancy.MovableDots(occupancy);
        return Army.PerUnit(unit => Math.Max(0, unit == Unit.Dot ? movableDots : occupancy.Staying[unit]));
    }

    /// <summary>
    /// How many orders of the price the budget covers. The space only limits an order that
    /// trains: with more units than space nothing is trained, whatever the unit takes.
    /// </summary>
    private static int Affordable(OrderCost budget, OrderCost price, bool takesSpace)
    {
        if (budget.Matter < 0 || (takesSpace && budget.Space < 0))
        {
            return 0;
        }
        int count = int.MaxValue;
        if (price.Matter > 0)
        {
            count = Math.Min(count, budget.Matter / price.Matter);
        }
        if (takesSpace && price.Space > 0)
        {
            count = Math.Min(count, budget.Space / price.Space);
        }
        return count;
    }
}
