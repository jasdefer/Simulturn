using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Upgrades;

namespace Simulturn.Core.Rules.Engine;

/// <summary>
/// What follows from the upgrade levels of a player, independent of the rule an upgrade changes.
/// </summary>
public static class UpgradeRules
{
    /// <summary>
    /// The effects of the upgrades a player has, each with its upgrade. Only
    /// the level a player has counts: the effect of a level is absolute and replaces the levels
    /// before it. A rule picks the kind of effect it applies and ignores the others.
    /// </summary>
    public static IEnumerable<(Upgrade Upgrade, UpgradeEffect Effect)> Effects(GameSettings settings, IReadOnlyDictionary<Upgrade, byte> upgradeLevels)
    {
        // Most armies have no upgrade, and every fight asks: nothing is allocated for them.
        return upgradeLevels.Count == 0 ? [] : EffectsOfLevels(settings, upgradeLevels);
    }

    private static IEnumerable<(Upgrade Upgrade, UpgradeEffect Effect)> EffectsOfLevels(GameSettings settings, IReadOnlyDictionary<Upgrade, byte> upgradeLevels)
    {
        foreach ((Upgrade upgrade, byte level) in upgradeLevels)
        {
            if (level == 0)
            {
                continue;
            }
            // A level of 1 means the first level, which is at index 0.
            yield return (upgrade, settings.Upgrades[upgrade].Levels[level - 1].Effect);
        }
    }

    /// <summary>
    /// The upgrade levels a player starts the game with: every entry of
    /// <see cref="GameSettings.StartUpgrades"/> is one level. The settings are known to every
    /// player, so the start upgrades of an opponent are no secret.
    /// </summary>
    public static ImmutableDictionary<Upgrade, byte> StartLevels(GameSettings settings, string playerId)
    {
        if (!settings.StartUpgrades.TryGetValue(playerId, out ImmutableArray<Upgrade> upgrades))
        {
            return ImmutableDictionary<Upgrade, byte>.Empty;
        }
        return upgrades.GroupBy(x => x).ToImmutableDictionary(x => x.Key, x => Convert.ToByte(x.Count()));
    }

    /// <summary>
    /// The matter a player with the given upgrade levels starts the game with: the start matter
    /// of the settings plus every <see cref="StartMatterBonus"/>. Only the start state asks here;
    /// a level researched during the game comes too late to change anything.
    /// </summary>
    public static int StartMatter(GameSettings settings, IReadOnlyDictionary<Upgrade, byte> upgradeLevels)
    {
        int matter = settings.StartMatter;
        foreach ((_, UpgradeEffect effect) in Effects(settings, upgradeLevels))
        {
            if (effect.Value is StartMatterBonus bonus)
            {
                matter += bonus.Matter;
            }
        }
        return matter;
    }

    /// <summary>
    /// The upgrades of a player that act on an army: every upgrade whose level is about a unit type
    /// in the army (<see cref="UnitBonus"/>), with its level, whatever it does to that unit. This is
    /// what somebody learns who fights the army, and it holds all a fight of the army depends on.
    /// An upgrade that is about no unit of the army stays hidden.
    /// </summary>
    public static ImmutableDictionary<Upgrade, byte> ActingOn(GameSettings settings, IReadOnlyDictionary<Upgrade, byte> upgradeLevels, Army army)
    {
        var acting = ImmutableDictionary.CreateBuilder<Upgrade, byte>();
        foreach ((Upgrade upgrade, UpgradeEffect effect) in Effects(settings, upgradeLevels))
        {
            Army bonus = UnitBonus(effect);
            if (EnumValues.Units.Any(unit => bonus[unit] != 0 && army[unit] > 0))
            {
                acting.Add(upgrade, upgradeLevels[upgrade]);
            }
        }
        return acting.ToImmutable();
    }

    /// <summary>
    /// What an effect gives per unit type, empty for an effect that is about no unit. It decides
    /// whether an army shows the upgrade (<see cref="ActingOn"/>), so a new kind of effect says here
    /// whether a fight lays it open.
    /// </summary>
    public static Army UnitBonus(UpgradeEffect effect)
    {
        return effect switch
        {
            FightExponentBonus bonus => bonus.Bonus,
            StructureDamageBonus bonus => bonus.Damage,
            ProvidedSpaceBonus => Army.Empty,
            StartMatterBonus => Army.Empty
        };
    }
}
