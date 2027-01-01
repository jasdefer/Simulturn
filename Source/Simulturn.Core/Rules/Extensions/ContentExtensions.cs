using Simulturn.Core.Rules.Model;

namespace Simulturn.Core.Rules.Extensions;

public static class ContentExtensions
{
    extension(Army army)
    {
        /// <summary>
        /// The types of which the army has units, in the order of the enum.
        /// </summary>
        public IEnumerable<Unit> UnitTypes => EnumValues.Units.Where(unit => army[unit] > 0);
    }

    extension(Compound compound)
    {
        /// <summary>
        /// The types of which the compound has buildings, in the order of the enum.
        /// </summary>
        public IEnumerable<Building> BuildingTypes => EnumValues.Buildings.Where(building => compound[building] > 0);
    }
}
