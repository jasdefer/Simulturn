using Simulturn.Core.Assessment;
using Simulturn.Core.Rules.Extensions;
using Simulturn.Core.Rules.Model;

namespace Simulturn.Bots.Catalog.Rules;

/// <summary>
/// What the <see cref="RuleBot"/> knows of a hexagon without telling the opponents apart.
/// </summary>
internal static class KnowledgeTotals
{
    extension(Knowledge knowledge)
    {
        /// <summary>
        /// The matter left on the hexagon as far as the player knows.
        /// </summary>
        public int MatterLeft(Hexagon hexagon) => knowledge.Matter(hexagon).Value;

        /// <summary>
        /// The buildings of all opponents on the hexagon as far as the player knows.
        /// </summary>
        public Compound OpponentBuildings(Hexagon hexagon) => knowledge.Buildings(hexagon).Value.Values.Sum();

        /// <summary>
        /// The units of everybody else on the hexagon as far as the player knows, neutral ones too.
        /// </summary>
        public int OtherUnits(Hexagon hexagon) => knowledge.Units(hexagon).Value.Values.Sum();
    }
}
