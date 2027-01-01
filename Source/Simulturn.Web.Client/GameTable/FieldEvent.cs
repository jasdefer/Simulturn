using System.Collections.Immutable;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Report;
using Simulturn.Web.Client.Sheets;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.GameTable;

/// <summary>
/// What happened on one field in one turn and can no longer be seen there: the fight and what it came
/// to, as far as the player knows it. At least one of the three is there.
/// </summary>
/// <param name="Turn">The turn whose sheet is the first to show the result.</param>
/// <param name="Canceled">The orders of the player that stopped. Nobody learns of the ones of an opponent.</param>
public sealed record FieldEvent(int Turn, Hexagon Hexagon, FightSummary? Fight, ImmutableArray<DestroyedBuildings> Destroyed, CanceledOrders? Canceled)
{
    /// <summary>
    /// The rest of it for whoever tells the fight already, or null if there was nothing else.
    /// </summary>
    public FieldEvent? WithoutFight => Destroyed.IsEmpty && Canceled is null ? null : this with { Fight = null };

    /// <summary>
    /// What happened on the field in the turn before the sheet, or null if nothing did.
    /// </summary>
    public static FieldEvent? Of(PlayerSheet sheet, IReadOnlyDictionary<string, PlayerLabel> players, Hexagon hexagon)
    {
        PlayerTurnReport report = sheet.View.Report;
        FightSummary? fight = report.Fights.TryGetValue(hexagon, out FightReport? fought) ? FightSummary.Of(fought, players) : null;
        ImmutableArray<DestroyedBuildings> destroyed =
        [
            .. report.Destructions
                .Where(destruction => destruction.Hexagon == hexagon)
                .Select(destruction => new DestroyedBuildings(players[destruction.OwnerId], players[destruction.AttackerId], destruction.Buildings))
                .OrderBy(buildings => buildings.Owner.Pen)
        ];
        CanceledOrders canceled = new(
            players[sheet.View.PlayerId],
            report.Activity.CanceledTrainings.GetValueOrDefault(hexagon),
            report.Activity.CanceledConstructions.GetValueOrDefault(hexagon),
            report.Activity.CanceledResearches.TryGetValue(hexagon, out Upgrade research) ? research : null);

        return fight is null && destroyed.IsEmpty && canceled.IsEmpty
            ? null
            : new FieldEvent(sheet.View.Turn, hexagon, fight, destroyed, canceled.IsEmpty ? null : canceled);
    }

    /// <summary>
    /// Everything that happened in the turn before the sheet, sorted by field.
    /// </summary>
    public static IEnumerable<FieldEvent> All(PlayerSheet sheet, IReadOnlyDictionary<string, PlayerLabel> players)
    {
        PlayerTurnReport report = sheet.View.Report;
        HashSet<Hexagon> hexagons =
        [
            .. report.Fights.Keys,
            .. report.Destructions.Select(destruction => destruction.Hexagon),
            .. report.Activity.CanceledTrainings.Keys,
            .. report.Activity.CanceledConstructions.Keys,
            .. report.Activity.CanceledResearches.Keys
        ];
        // In most turns nothing happened.
        return hexagons.Count == 0
            ? []
            : sheet.View.GameSettings.Hexagons.Where(hexagons.Contains).Select(hexagon => Of(sheet, players, hexagon)!);
    }
}

/// <summary>
/// The buildings of one player that another one destroyed.
/// </summary>
public sealed record DestroyedBuildings(PlayerLabel Owner, PlayerLabel Attacker, Compound Buildings);

/// <summary>
/// The orders of a player that were on their way and never came to be.
/// </summary>
public sealed record CanceledOrders(PlayerLabel Owner, Army Trainings, Compound Constructions, Upgrade? Research)
{
    public bool IsEmpty => Trainings.IsEmpty && Constructions.IsEmpty && Research is null;
}
