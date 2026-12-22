using Simulturn.Core.Rules.Model;

namespace Simulturn.Core.Rules.Extensions;

public static class CollectionExtensions
{
    extension(IEnumerable<Army> armies)
    {
        public Army Sum()
        {
            Army sum = Army.Empty;
            foreach (Army army in armies)
            {
                sum += army;
            }
            return sum;
        }
    }

    extension(IEnumerable<Compound> compounds)
    {
        public Compound Sum()
        {
            Compound sum = Compound.Empty;
            foreach (Compound compound in compounds)
            {
                sum += compound;
            }
            return sum;
        }
    }

    extension(ImmutableDictionary<TurnHexagon, Army> trainings)
    {
        /// <summary>
        /// The pending trainings on the hexagon, all completion turns added up.
        /// </summary>
        public Army On(Hexagon hexagon)
        {
            Army sum = Army.Empty;
            if (trainings.IsEmpty)
            {
                return sum;
            }
            foreach ((TurnHexagon key, Army training) in trainings)
            {
                if (key.Hexagon == hexagon)
                {
                    sum += training;
                }
            }
            return sum;
        }
    }

    extension(ImmutableDictionary<TurnHexagon, Compound> constructions)
    {
        /// <summary>
        /// The pending constructions on the hexagon, all completion turns added up.
        /// </summary>
        public Compound On(Hexagon hexagon)
        {
            Compound sum = Compound.Empty;
            if (constructions.IsEmpty)
            {
                return sum;
            }
            foreach ((TurnHexagon key, Compound construction) in constructions)
            {
                if (key.Hexagon == hexagon)
                {
                    sum += construction;
                }
            }
            return sum;
        }
    }
}
