using Simulturn.Core.Engine;
using Simulturn.Core.Model;
using Simulturn.Core.Model.Report;

namespace Simulturn.Bots.Catalog.Rules;

/// <summary>
/// What may stand on a hexagon at the end of the turn besides the own army: the neutral army
/// there, which never moves, and the units of opponents that can reach it.
/// </summary>
internal readonly record struct Opposition(Army Neutral, int Opponents)
{
    public bool IsEmpty => Neutral.IsEmpty && Opponents <= 0;
}

/// <summary>
/// A fight on a hexagon as far as the player can tell. A neutral army is known from the settings.
/// The sight shows only the number of units of an opponent, not their types: without knowing more
/// the bot takes every fighting type to be equally likely, as it does for its own target mix, and
/// no upgrades. Every side fights every other one, as in <see cref="Combat.Fight"/>.
/// </summary>
internal static class FightForecast
{
    private const string Estimate = "Estimate";
    private static readonly ImmutableArray<Unit> _fighters = [.. Enum.GetValues<Unit>().Where(x => x != Unit.Dot)];

    public static Opposition At(Situation situation, Hexagon hexagon)
    {
        return new Opposition(situation.NeutralArmy(hexagon), situation.OpponentsReaching(hexagon));
    }

    public static Army Survivors(Situation situation, Army army, Opposition opposition)
    {
        return opposition.IsEmpty ? army : army - Fight(situation, army, opposition).Losses[situation.View.PlayerId];
    }

    public static FightReport Fight(Situation situation, Army army, Opposition opposition)
    {
        Dictionary<string, Combatant> combatants = new()
        {
            { situation.View.PlayerId, new Combatant() { Army = army, UpgradeLevels = situation.Player.UpgradeLevels } }
        };
        if (!opposition.Neutral.IsEmpty)
        {
            combatants.Add(Neutral.Id, new Combatant() { Army = opposition.Neutral });
        }
        if (opposition.Opponents > 0)
        {
            combatants.Add(Estimate, new Combatant() { Army = EvenlyMixed(opposition.Opponents) });
        }
        return Combat.Fight(situation.Settings, combatants);
    }

    /// <summary>
    /// A part of the army with the given number of units, its types in the proportions of the
    /// army as far as whole units allow.
    /// </summary>
    public static Army Slice(Army army, int units)
    {
        int total = army.Total;
        if (units >= total)
        {
            return army;
        }
        if (units <= 0)
        {
            return Army.Empty;
        }
        List<(Unit Unit, double Exact)> shares = [.. Enum.GetValues<Unit>().Select(x => (x, (double)army[x] * units / total))];
        Army slice = Army.PerUnit(unit => (int)Math.Floor(shares.Single(x => x.Unit == unit).Exact));
        int left = units - slice.Total;
        foreach ((Unit unit, _) in shares.OrderByDescending(x => x.Exact - Math.Floor(x.Exact)).ThenBy(x => x.Unit).Take(left))
        {
            slice = slice.AddUnit(unit, 1);
        }
        return slice;
    }

    /// <summary>
    /// The units spread over the fighting types as evenly as whole units allow.
    /// </summary>
    private static Army EvenlyMixed(int units)
    {
        return Army.PerUnit(unit =>
        {
            int index = _fighters.IndexOf(unit);
            return index < 0 ? 0 : units / _fighters.Length + (index < units % _fighters.Length ? 1 : 0);
        });
    }
}
