namespace Simulturn.Core.Rules.Model.Upgrades;

/// <summary>
/// What an upgrade does at one level. The cases are the closed set of effect kinds; every kind
/// is applied at the one place of its rule: the fight exponent in <see cref="Engine.Combat.GetExponent"/>,
/// the start matter in <see cref="Engine.UpgradeRules.StartMatter"/>, the space of a building in
/// <see cref="Engine.Occupancy.ProvidedSpace"/>, the damage to buildings in <see cref="Engine.Destruction.StructureDamage"/>.
/// A case holds its bonus in the shape of the setting it is added to, so it names what it acts on
/// and by how much at once: a value per unit type is an <see cref="Army"/>, a value per building
/// type a <see cref="Compound"/>.
/// </summary>
public union UpgradeEffect(FightExponentBonus, StartMatterBonus, ProvidedSpaceBonus, StructureDamageBonus)
{
    public override string ToString() => Value?.ToString() ?? nameof(UpgradeEffect);
}

/// <summary>
/// Raises the fight exponent per unit type, on top of <see cref="GameSettings.FightExponent"/>
/// and divided by 100 like it, so 10 means 0.1. An opponent who fights an army with one of
/// these unit types learns the level of the upgrade, see <see cref="Engine.UpgradeRules.ActingOn"/>.
/// </summary>
public sealed record FightExponentBonus(Army Bonus);

/// <summary>
/// Raises the matter a player starts the game with. It counts only for a player who has the
/// upgrade from the start (<see cref="GameSettings.StartUpgrades"/>); researched during the
/// game it changes nothing.
/// </summary>
public sealed record StartMatterBonus(int Matter);

/// <summary>
/// Raises the space per building type, on top of <see cref="GameSettings.ProvidedSpace"/>.
/// The buildings a player already has give it from the turn the level completes.
/// </summary>
public sealed record ProvidedSpaceBonus(Compound Space);

/// <summary>
/// Raises the damage to buildings per unit type, on top of <see cref="GameSettings.StructureDamage"/>.
/// </summary>
public sealed record StructureDamageBonus(Army Damage);
