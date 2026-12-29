using Simulturn.Core.Rules.Model;
using Simulturn.Core.Rules.Model.Commands;
using Simulturn.Core.Rules.Model.State.Validation;

namespace Simulturn.Web.Client.Slips;

/// <summary>
/// One sign of the strip that orders, as <see cref="OrderSignButton"/> shows it.
/// </summary>
/// <param name="Key">The letter of its key.</param>
/// <param name="Turns">How long it takes from its order on.</param>
/// <param name="Ordered">How many of it are ordered on the field and can be taken back.</param>
/// <param name="Refusal">Why it cannot be ordered now, or null if it can.</param>
public sealed record OrderSign(Orderable What, char Key, OrderCost Price, int Turns, int Ordered, CommandValidation? Refusal)
{
    /// <summary>
    /// The building the field lacks for it.
    /// </summary>
    public Building? Lacks => Refusal?.Value is MissingBuildingForTraining { BuildingCount: 0 } missing ? GameSettings.TrainingBuilding(missing.Unit) : null;

    /// <summary>
    /// The word that stands in place of the price, or null where the price stays: if it can be
    /// ordered, and also if only the matter is short, since the price then says how much.
    /// </summary>
    public string? Reason => Refusal switch
    {
        null or InsufficientMatter => null,
        InsufficientSpace => "space",
        MissingBuildingForTraining { BuildingCount: 0 } => "no",
        MissingBuildingForTraining => "busy",
        MissingDotsForConstruction or MovementLeavesConstructionWithoutDot => "no dot",
        HexagonNotBuildable => "no site",
        { } refusal => throw NoRefusalOfAnOrder(refusal)
    };

    /// <summary>
    /// Whether a click on the sign does something now.
    /// </summary>
    /// <param name="rubbing">Whether it takes back now instead of ordering.</param>
    public bool HasEffect(bool rubbing) => rubbing ? Ordered > 0 : Refusal is null;

    internal static InvalidOperationException NoRefusalOfAnOrder(CommandValidation refusal) => new($"Neither a training nor a construction is refused with {refusal}.");
}
