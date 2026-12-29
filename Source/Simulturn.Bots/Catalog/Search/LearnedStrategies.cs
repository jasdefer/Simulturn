using Simulturn.Core.Rules.Model;

namespace Simulturn.Bots.Catalog.Search;

/// <summary>
/// The strategies the lab has learned by letting a strategy play against itself, one per kind of
/// map: what pays on a map of nothing but two homes loses on one with guarded fields.
/// <para>
/// The numbers stand in the other file of this class, which the study <c>learn</c> of the lab
/// writes. After a change of the rules or of the <see cref="Steward"/> they are learned again,
/// not adjusted by hand.
/// </para>
/// </summary>
public static partial class LearnedStrategies
{
    /// <summary>
    /// The strategy for the kind of map the settings hold.
    /// </summary>
    public static Strategy For(GameSettings settings)
    {
        bool hasFreeFields = false;
        foreach (HexagonSettings hexagon in settings.HexagonSettings.Values)
        {
            if (!hexagon.NeutralArmy.IsEmpty)
            {
                return Guarded;
            }
            hasFreeFields |= hexagon.PlayerInitialization is null && hexagon.Matter > 0;
        }
        return hasFreeFields ? FreeFields : HomeOnly;
    }
}
