using Simulturn.Core.Engine;
using Simulturn.Core.Model;
using Simulturn.Core.Model.Report;

namespace Simulturn.Bots.Catalog.Rules;

/// <summary>
/// What is left of an own army after a fight on a hexagon, as far as the player can tell. The
/// sight shows only the number of units of an opponent, not their types. Without knowing more the
/// bot takes every fighting type to be equally likely, as it does for its own target mix, and no
/// upgrades. A neutral army is known from the settings as long as nothing of it has fallen.
/// </summary>
internal static class FightForecast
{
    private const string Estimate = "Estimate";
    private static readonly ImmutableArray<Unit> _fighters = [.. Enum.GetValues<Unit>().Where(x => x != Unit.Dot)];

    public static Army Survivors(Situation situation, Army army, Hexagon hexagon)
    {
        int units = situation.KnownUnits(hexagon);
        Army neutral = situation.Settings.HexagonSettings[hexagon].NeutralArmy;
        if (!neutral.IsEmpty && neutral.Total == units)
        {
            return Survivors(situation, army, neutral);
        }
        return Survivors(situation, army, units);
    }

    public static Army Survivors(Situation situation, Army army, int opponentUnits)
    {
        return opponentUnits <= 0 ? army : Survivors(situation, army, EvenlyMixed(opponentUnits));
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

    private static Army Survivors(Situation situation, Army army, Army opponent)
    {
        string player = situation.View.PlayerId;
        FightReport fight = Combat.Fight(situation.Settings, new Dictionary<string, Combatant>()
        {
            { player, new Combatant() { Army = army, UpgradeLevels = situation.Player.UpgradeLevels } },
            { Estimate, new Combatant() { Army = opponent } }
        });
        return army - fight.Losses[player];
    }
}
