using Simulturn.Core.Rules.Engine;
using Simulturn.Core.Rules.Model;

namespace Simulturn.Bots.Catalog;

/// <summary>
/// What the bots assume of the types an army is trained of to fight
/// (<see cref="Combat.CounteringUnits"/>) when they know nothing better.
/// </summary>
internal static class FightingUnits
{
    /// <summary>
    /// One unit of every fighting type. A multiple of it is an army of equal parts.
    /// </summary>
    public static Army OneOfEach { get; } = Army.PerUnit(unit => Combat.CounteringUnits.Contains(unit) ? 1 : 0);
}
