using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Upgrades;

namespace Simulturn.Core.Rules.Engine;

/// <summary>
/// The rule of destroying buildings. Knows only an army and the buildings it stands on. The turn
/// resolution calls it for the armies left after the fights, a client that forecasts a raid
/// passes the army it expects to arrive.
/// </summary>
public static class Destruction
{
    /// <summary>
    /// The buildings of the compound the army destroys in one turn. Every unit adds its structure
    /// damage. The damage is spent on the buildings with the lowest armor first, a building falls
    /// only when its whole armor is paid, and what is left over is lost.
    /// </summary>
    /// <param name="upgradeLevels">The upgrade levels of the owner of the army.</param>
    public static Compound Of(GameSettings settings, IReadOnlyDictionary<Upgrade, byte> upgradeLevels, Army army, Compound compound)
    {
        double damage = StructureDamage(settings, upgradeLevels) * army;
        Compound destroyed = Compound.Empty;
        foreach (Building building in EnumValues.Buildings.OrderBy(x => settings.Armor[x]))
        {
            short count = (short)Math.Min(compound[building], Math.Floor(damage / (double)settings.Armor[building]));
            if (count <= 0)
            {
                continue;
            }
            damage -= count * settings.Armor[building];
            destroyed += Compound.FromBuilding(building, count);
        }
        return destroyed;
    }

    /// <summary>
    /// The damage one unit of every type deals to buildings for a player with the given upgrade
    /// levels: the damage of the settings plus every <see cref="StructureDamageBonus"/> on the unit
    /// types its upgrade acts on.
    /// </summary>
    public static Army StructureDamage(GameSettings settings, IReadOnlyDictionary<Upgrade, byte> upgradeLevels)
    {
        Army damage = settings.StructureDamage;
        foreach ((UpgradeDefinition definition, UpgradeEffect effect) in UpgradeRules.Effects(settings, upgradeLevels))
        {
            if (effect.Value is not StructureDamageBonus bonus)
            {
                continue;
            }
            foreach (Unit unit in definition.AffectedUnits)
            {
                damage = damage.AddUnit(unit, bonus.Damage);
            }
        }
        return damage;
    }
}
