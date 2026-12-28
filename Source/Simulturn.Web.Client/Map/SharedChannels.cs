using System.Collections.Immutable;
using Simulturn.Core.Rules.Extensions;
using Simulturn.Core.Rules.Model;
using Simulturn.Web.Client.Drawing;
using Simulturn.Web.Client.Sheets;
using Simulturn.Web.Client.Signs;

namespace Simulturn.Web.Client.Map;

/// <summary>
/// The channels that mean the same in every view that fills them.
/// </summary>
internal static class SharedChannels
{
    /// <summary>
    /// The owner with the most of something, or null if nobody has any.
    /// </summary>
    public static FieldOwner? Most(KnownField field, Func<FieldOwner, int> count)
    {
        return field.Owners.Where(owner => count(owner) > 0).MaxBy(count);
    }

    /// <summary>
    /// The border of whoever built on the field, dashed while nothing is finished.
    /// </summary>
    public static FieldBorder? Border(KnownField field, IReadOnlyDictionary<string, PlayerLabel> players)
    {
        if (Most(field, owner => owner.Buildings.Sum()) is { } built)
        {
            return new FieldBorder(players[built.PlayerId].Pen, LineKind.Solid);
        }
        if (Most(field, owner => owner.BuildingsInConstruction.Sum()) is { } building)
        {
            return new FieldBorder(players[building.PlayerId].Pen, LineKind.Dashed);
        }
        return null;
    }

    /// <summary>
    /// The mix of the units of an owner with what it trains there, or null where the units were only counted.
    /// </summary>
    public static FieldRing? Ring(FieldOwner owner, Pen pen)
    {
        if (owner.UnitsOfUnknownType > 0)
        {
            return null;
        }
        ImmutableArray<RingPart> parts = [.. Parts(owner.Units, LineKind.Solid), .. Parts(owner.UnitsInTraining, LineKind.Dashed)];
        return parts.IsEmpty ? null : new FieldRing(pen, parts);
    }

    /// <summary>
    /// How old what the field shows is, or null for what is seen now. What is your own is always
    /// seen now, and a field that shows nothing has no age.
    /// </summary>
    /// <param name="sight">How current the center is, or without one the border.</param>
    public static int? Age(FieldNumber? center, FieldBorder? border, Sight sight)
    {
        bool showsWhatIsNotYours = center is not null || border is { } shown && shown.Pen != Pen.Own;
        return showsWhatIsNotYours && sight.Age > 0 ? sight.Age : null;
    }

    private static IEnumerable<RingPart> Parts(Army army, LineKind kind)
    {
        // The fighting units first: they are what a mix is about.
        return Enum.GetValues<Unit>()
            .Where(unit => army[unit] > 0)
            .OrderBy(unit => unit == Unit.Dot)
            .Select(unit => new RingPart(unit, army[unit], kind));
    }
}
