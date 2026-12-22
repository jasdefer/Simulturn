namespace Simulturn.Core.Rules.Model.Upgrades;

/// <summary>
/// What an upgrade does at one level. The cases are the closed set of effect kinds; every kind
/// is applied at the one place of its rule: the fight exponent in <see cref="Engine.Combat.GetExponent"/>,
/// the start matter in <see cref="Engine.UpgradeRules.StartMatter"/>, the space of a building in
/// <see cref="Engine.Occupancy.ProvidedSpace"/>, the damage to buildings in <see cref="Engine.Destruction.Of"/>.
/// </summary>
public union UpgradeEffect(FightExponentBonus, StartMatterBonus, ProvidedSpaceBonus, StructureDamageBonus)
{
    public override string ToString() => Value?.ToString() ?? nameof(UpgradeEffect);
}

/// <summary>
/// Raises the fight exponent of the unit types the upgrade acts on. The bonus is divided by
/// 100 like <see cref="GameSettings.FightExponent"/>, so 10 means 0.1.
/// </summary>
public sealed record FightExponentBonus(short Bonus);

/// <summary>
/// Raises the matter a player starts the game with. It counts only for a player who has the
/// upgrade from the start (<see cref="GameSettings.StartUpgrades"/>); researched during the
/// game it changes nothing. It acts on no unit type, so no fight shows it.
/// </summary>
public sealed record StartMatterBonus(int Matter);

/// <summary>
/// Raises the space every building of the types the upgrade acts on gives
/// (<see cref="UpgradeDefinition.AffectedBuildings"/>), on top of <see cref="GameSettings.ProvidedSpace"/>.
/// The buildings a player already has give it from the turn the level completes.
/// </summary>
public sealed record ProvidedSpaceBonus(short Space);

/// <summary>
/// Raises the damage every unit of the types the upgrade acts on deals to buildings, on top of
/// <see cref="GameSettings.StructureDamage"/>.
/// </summary>
public sealed record StructureDamageBonus(short Damage);
