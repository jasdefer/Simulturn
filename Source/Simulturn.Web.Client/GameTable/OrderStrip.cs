using System.Collections.Immutable;
using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State;
using Simulturn.Core.Rules.Model.State.Validation;
using Simulturn.Web.Client.Sheets;
using Simulturn.Web.Client.Slips;

namespace Simulturn.Web.Client.GameTable;

/// <summary>
/// The signs a field is ordered with, one per type: the units, and below them the buildings. A
/// building stands below the unit it trains, so what a unit lacks is found right beneath it, and the
/// keys lie on the keyboard as the signs do. It is the one place where the buildings are not in the
/// order of their enum.
/// </summary>
/// <param name="Left">The matter and the space the orders entered so far leave.</param>
public sealed record OrderStrip(ImmutableArray<OrderSign> Units, ImmutableArray<OrderSign> Buildings, OrderCost Left)
{
    private static readonly ImmutableArray<(Unit Unit, char Key)> _units = [.. Enum.GetValues<Unit>().Zip("QWER")];

    private static readonly ImmutableArray<(Building Building, char Key)> _buildings =
        [.. _units.Select(place => GameSettings.TrainingBuilding(place.Unit)).Union(Enum.GetValues<Building>()).Zip("ASDFG")];

    /// <summary>
    /// The strip of a field, or null where you have neither a building nor a dot: nothing can be
    /// ordered there, whatever you can pay.
    /// </summary>
    public static OrderStrip? Of(PlayerSheet sheet, Hexagon hexagon)
    {
        GameSettings settings = sheet.View.GameSettings;
        PlayerState player = sheet.View.PlayerState;
        if (!player.Compounds.ContainsKey(hexagon) && player.Armies.GetValueOrDefault(hexagon).Dot == 0)
        {
            return null;
        }

        return new OrderStrip(
            [.. _units.Select(place => new OrderSign(place.Unit, place.Key, Costs.Training(settings, place.Unit), settings.TrainingDuration[place.Unit], Ordering.Ordered(sheet, hexagon, place.Unit), Ordering.Refusal(sheet, hexagon, place.Unit)))],
            [.. _buildings.Select(place => new OrderSign(place.Building, place.Key, Costs.Construction(settings, place.Building), settings.ConstructionDuration[place.Building], Ordering.Ordered(sheet, hexagon, place.Building), Ordering.Refusal(sheet, hexagon, place.Building)))],
            Costs.Budget(settings, player, sheet.Commands));
    }

    /// <summary>
    /// What a key orders, or null for a key of something else.
    /// </summary>
    /// <param name="code">The place of the key on the keyboard, whatever letter the layout gives it.</param>
    public static Orderable? OfKey(string code)
    {
        foreach ((Unit unit, char key) in _units)
        {
            if (code == $"Key{key}")
            {
                return unit;
            }
        }
        foreach ((Building building, char key) in _buildings)
        {
            if (code == $"Key{key}")
            {
                return building;
            }
        }
        return null;
    }

    /// <summary>
    /// What the line below the signs says about one of them: what it takes, or why it cannot be ordered.
    /// </summary>
    public string Sentence(OrderSign sign) => sign.Refusal switch
    {
        null => sign.What switch
        {
            Unit => $"{sign.What} · {Turns(sign.Turns)} · {sign.Price.Space} space",
            Building => $"{sign.What} · {Turns(sign.Turns)} · takes a dot"
        },
        { } refusal => $"{sign.What}: {refusal switch
        {
            InsufficientMatter => $"{sign.Price.Matter} matter, {Left.Matter} left",
            InsufficientSpace => $"{sign.Price.Space} space, {Math.Max(0, Left.Space)} left",
            MissingBuildingForTraining { BuildingCount: 0 } missing => $"needs a {GameSettings.TrainingBuilding(missing.Unit)} here",
            MissingBuildingForTraining missing => $"every {GameSettings.TrainingBuilding(missing.Unit)} is busy",
            MissingDotsForConstruction or MovementLeavesConstructionWithoutDot => "no free dot here",
            HexagonNotBuildable => "nothing can be built here",
            _ => throw OrderSign.NoRefusalOfAnOrder(refusal)
        }}"
    };

    /// <summary>
    /// What the line says while it tells about no sign: how an order is taken back.
    /// </summary>
    /// <param name="rubbing">Whether the strip takes back now instead of ordering.</param>
    public string Hint(bool rubbing) => (rubbing, Units.Concat(Buildings).Any(sign => sign.Ordered > 0)) switch
    {
        (true, true) => "Take back: press its key or click it",
        (true, false) => "No training or construction to take back",
        (false, true) => "Shift: take back",
        (false, false) => ""
    };

    private static string Turns(int turns) => turns == 1 ? "1 turn" : $"{turns} turns";
}

/// <summary>
/// One press of a key that could order nothing. It is a class and no record: a second press of the
/// same key is another one, and the strip tells its reason anew.
/// </summary>
public sealed class OrderKeyPress(Orderable what)
{
    public Orderable What { get; } = what;
}
