using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.State;

namespace Simulturn.Bots.Catalog.Search;

/// <summary>
/// What an opponent can tell of the army of a player without seeing it, and what it trains if it
/// counters that. The sight shows the number of units, never their types: an opponent knows the
/// training buildings of the player and the units the player kept in its last fight with an
/// opponent. So the player is taken to have those units, and the rest of its fighting units in
/// the shares of its training buildings. This is a guess of the bot about how an opponent
/// thinks, not a rule.
/// </summary>
internal static class Exposure
{
    /// <summary>
    /// The mix an opponent trains that counters what it can tell of the player: for every
    /// fighting unit it expects, one that counters it.
    /// </summary>
    /// <param name="shown">The fighting units the player kept in its last fight with an opponent.</param>
    /// <param name="plan">The plan of the player: a training building for a type of its mix counts as built.</param>
    public static Army Feared(PlayerState player, Army shown, Plan plan)
    {
        Compound buildings = Compound.Empty;
        foreach (Compound compound in player.Compounds.Values)
        {
            buildings += compound;
        }
        foreach (Compound construction in player.Constructions.Values)
        {
            buildings += construction;
        }
        Army fighters = Army.Empty;
        foreach (Army army in player.Armies.Values)
        {
            fighters += army;
        }
        foreach (Army training in player.Trainings.Values)
        {
            fighters += training;
        }
        fighters = fighters with { Dot = 0 };

        Army slots = Occupancy.TrainingSlots(buildings);
        slots = Army.PerUnit(unit => unit == Unit.Dot ? 0 : Math.Max(slots[unit], plan.Mix[unit] > 0 ? 1 : 0));
        if (slots.IsEmpty)
        {
            slots = Army.PerUnit(unit => unit == Unit.Dot ? 0 : 1);
        }
        Army known = Army.Min(shown with { Dot = 0 }, fighters);
        int rest = Math.Max(1, fighters.Total - known.Total);
        // Whole numbers: the known units scaled by the size of the production, the production
        // by the units beyond the known ones.
        Army expected = Army.PerUnit(unit => Math.Min(short.MaxValue, slots.Total * known[unit] + rest * slots[unit]));
        return Army.PerUnit(unit => Combat.CounteringUnits.Where(x => Combat.CounteredBy(x) == unit).Sum(x => (int)expected[x]));
    }
}
